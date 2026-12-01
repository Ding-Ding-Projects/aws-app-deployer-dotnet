using Amazon.CloudFormation;
using Amazon.CloudFormation.Model;
using Amazon.ECS.Model;
using Amazon.ElasticLoadBalancingV2.Model;
using AwsAppDeployer.Models;
using System.Net;
using System.Net.Http;
using InvalidOperationException = System.InvalidOperationException;
using Task = System.Threading.Tasks.Task;

namespace AwsAppDeployer.Services;

public sealed class LoadBalancedStack
{
    private readonly NetworkPreflight _networkPreflight = new();

    public string BuildTemplate() => Template;

    public async Task<DeploymentResult> CheckHealthAsync(
        AwsSession session,
        ManagedDeployment deployment,
        CancellationToken cancellationToken)
    {
        using var ecs = session.CreateEcsClient();
        using var loadBalancing = session.CreateLoadBalancingClient();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        var services = await ecs.DescribeServicesAsync(new DescribeServicesRequest
        {
            Cluster = deployment.EcsClusterName,
            Services = [deployment.EcsServiceName]
        }, cancellationToken);
        var failure = services.Failures.FirstOrDefault();
        if (failure is not null)
            throw new InvalidOperationException($"ECS could not inspect the recorded service '{deployment.EcsServiceName}': {failure.Reason ?? failure.Detail ?? "unknown reason"}.");
        var service = services.Services.SingleOrDefault()
            ?? throw new InvalidOperationException($"ECS did not return the recorded service '{deployment.EcsServiceName}'.");
        var targetHealth = await loadBalancing.DescribeTargetHealthAsync(new DescribeTargetHealthRequest
        {
            TargetGroupArn = deployment.TargetGroupArn
        }, cancellationToken);
        var healthyTargets = targetHealth.TargetHealthDescriptions.Count(target =>
            string.Equals(target.TargetHealth?.State?.Value, "healthy", StringComparison.OrdinalIgnoreCase));
        var desiredCount = service.DesiredCount ?? 0;
        var runningCount = service.RunningCount ?? 0;
        var pendingCount = service.PendingCount ?? 0;
        if (desiredCount == 0 || runningCount < desiredCount || pendingCount > 0 || healthyTargets < desiredCount)
            throw new InvalidOperationException($"The recorded service is not currently healthy: {runningCount}/{desiredCount} tasks running, {pendingCount} pending, and {healthyTargets}/{desiredCount} healthy targets. The catalog was not updated with a successful health check.");

        var healthUri = new UriBuilder(deployment.ServiceUrl)
        {
            Path = deployment.HealthCheckPath,
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;
        using var response = await http.GetAsync(healthUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var statusCode = (int)response.StatusCode;
        if (statusCode is < 200 or > 399)
            throw new InvalidOperationException($"The recorded service has {runningCount}/{desiredCount} tasks and {healthyTargets} healthy targets, but the application health endpoint returned HTTP {statusCode}. The catalog was not updated with a successful health check.");

        return new DeploymentResult(
            deployment.StackName,
            deployment.Id,
            deployment.ServiceUrl,
            deployment.EcsClusterName,
            deployment.EcsServiceName,
            deployment.TargetGroupArn,
            desiredCount,
            runningCount,
            healthyTargets,
            statusCode,
            DateTimeOffset.UtcNow);
    }

    public async Task<DeploymentResult> CreateAsync(
        AwsSession session,
        DeploymentPlan plan,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        plan.ValidateForDeployment();
        await _networkPreflight.ValidateAsync(session, plan, cancellationToken);
        using var cloudFormation = session.CreateCloudFormationClient();
        output("Creating a new CloudFormation stack with termination protection enabled.");
        try
        {
            await cloudFormation.CreateStackAsync(new CreateStackRequest
            {
                StackName = plan.StackName,
                TemplateBody = Template,
                Capabilities = ["CAPABILITY_IAM"],
                EnableTerminationProtection = true,
                OnFailure = "ROLLBACK",
                Parameters =
                [
                    new Parameter { ParameterKey = "ProjectName", ParameterValue = plan.ProjectName },
                    new Parameter { ParameterKey = "ImageUri", ParameterValue = plan.ImageUri },
                    new Parameter { ParameterKey = "ContainerPort", ParameterValue = plan.ContainerPort.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                    new Parameter { ParameterKey = "DesiredTaskCount", ParameterValue = plan.DesiredTaskCount.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                    new Parameter { ParameterKey = "HealthCheckPath", ParameterValue = plan.HealthCheckPath },
                    new Parameter { ParameterKey = "VpcId", ParameterValue = plan.VpcId },
                    new Parameter { ParameterKey = "PublicSubnetIds", ParameterValue = string.Join(',', plan.PublicSubnetIds) },
                    new Parameter { ParameterKey = "PrivateSubnetIds", ParameterValue = string.Join(',', plan.PrivateSubnetIds) },
                    new Parameter { ParameterKey = "TlsCertificateArn", ParameterValue = plan.TlsCertificateArn }
                ],
                Tags = [new Amazon.CloudFormation.Model.Tag { Key = "ManagedBy", Value = "AwsAppDeployer" }, new Amazon.CloudFormation.Model.Tag { Key = "Project", Value = plan.ProjectName }]
            }, cancellationToken);
        }
        catch (AmazonCloudFormationException exception) when (exception.ErrorCode == "AlreadyExistsException")
        {
            throw new System.InvalidOperationException($"Stack '{plan.StackName}' already exists. Updating or removing existing stacks is not enabled in this initial release.", exception);
        }

        var started = DateTimeOffset.UtcNow;
        while (DateTimeOffset.UtcNow - started < TimeSpan.FromMinutes(90))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(TimeSpan.FromSeconds(15), cancellationToken);
            var response = await cloudFormation.DescribeStacksAsync(new DescribeStacksRequest { StackName = plan.StackName }, cancellationToken);
            var stack = response.Stacks.SingleOrDefault()
                ?? throw new System.InvalidOperationException("CloudFormation no longer returned the stack being monitored.");
            var state = stack.StackStatus?.Value ?? "UNKNOWN";
            output($"Stack state: {state}{(string.IsNullOrWhiteSpace(stack.StackStatusReason) ? string.Empty : $". {stack.StackStatusReason}")}");

            if (state == "CREATE_COMPLETE")
            {
                var outputs = stack.Outputs.ToDictionary(
                    item => item.OutputKey ?? string.Empty,
                    item => item.OutputValue ?? string.Empty,
                    StringComparer.Ordinal);
                return await WaitForServiceHealthAsync(
                    session,
                    plan,
                    stack.StackId ?? plan.StackName,
                    GetOutput(outputs, "ServiceUrl"),
                    GetOutput(outputs, "EcsClusterName"),
                    GetOutput(outputs, "EcsServiceName"),
                    GetOutput(outputs, "TargetGroupArn"),
                    output,
                    cancellationToken);
            }

            if (state.EndsWith("_FAILED", StringComparison.Ordinal) || state == "ROLLBACK_COMPLETE")
                throw new System.InvalidOperationException($"CloudFormation ended in {state}. Review the stack events in the AWS console; the application did not report a working service.");
        }

        throw new TimeoutException("CloudFormation has not reached a terminal state after 90 minutes. The stack may still be running; inspect it before starting another deployment.");
    }

    private static async Task<DeploymentResult> WaitForServiceHealthAsync(
        AwsSession session,
        DeploymentPlan plan,
        string stackId,
        string serviceUrl,
        string clusterName,
        string serviceName,
        string targetGroupArn,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        using var ecs = session.CreateEcsClient();
        using var loadBalancing = session.CreateLoadBalancingClient();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        var healthUri = new UriBuilder(serviceUrl)
        {
            Path = plan.HealthCheckPath,
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;
        var deadline = DateTimeOffset.UtcNow.AddMinutes(20);

        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var serviceResponse = await ecs.DescribeServicesAsync(new DescribeServicesRequest
            {
                Cluster = clusterName,
                Services = [serviceName]
            }, cancellationToken);
            var serviceFailure = serviceResponse.Failures.FirstOrDefault();
            if (serviceFailure is not null)
                throw new InvalidOperationException($"ECS could not inspect service '{serviceName}': {serviceFailure.Reason ?? serviceFailure.Detail ?? "unknown reason"}.");
            var service = serviceResponse.Services.SingleOrDefault()
                ?? throw new InvalidOperationException($"ECS did not return service '{serviceName}' for cluster '{clusterName}'.");
            if (string.Equals(service.Status, "INACTIVE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"ECS service '{serviceName}' became inactive before reaching a healthy state. The CloudFormation stack remains in place; inspect it before retrying.");

            var targetResponse = await loadBalancing.DescribeTargetHealthAsync(new DescribeTargetHealthRequest
            {
                TargetGroupArn = targetGroupArn
            }, cancellationToken);
            var targets = targetResponse.TargetHealthDescriptions;
            var healthyTargets = targets.Count(target => string.Equals(target.TargetHealth?.State?.Value, "healthy", StringComparison.OrdinalIgnoreCase));
            var desiredCount = service.DesiredCount ?? 0;
            var runningCount = service.RunningCount ?? 0;
            var pendingCount = service.PendingCount ?? 0;
            output($"Service health: {runningCount}/{desiredCount} tasks running, {healthyTargets} healthy load-balancer targets, {pendingCount} pending.");

            var serviceReady = desiredCount > 0 && runningCount >= desiredCount && pendingCount == 0;
            if (serviceReady && healthyTargets >= desiredCount)
            {
                try
                {
                    using var response = await http.GetAsync(healthUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                    var statusCode = (int)response.StatusCode;
                    if (statusCode is >= 200 and <= 399)
                    {
                        output($"Application health endpoint responded with HTTP {statusCode}; target group reports {healthyTargets} healthy targets.");
                        return new DeploymentResult(
                            plan.StackName,
                            stackId,
                            serviceUrl,
                            clusterName,
                            serviceName,
                            targetGroupArn,
                            desiredCount,
                            runningCount,
                            healthyTargets,
                            statusCode,
                            DateTimeOffset.UtcNow);
                    }

                    output($"Application health endpoint returned HTTP {statusCode}; the service is not reported ready.");
                }
                catch (HttpRequestException exception)
                {
                    output($"Application health endpoint is not reachable yet: {exception.GetBaseException().Message}");
                }
                catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    output("Application health endpoint request timed out; checking again while the health window remains open.");
                }
            }

            var remaining = deadline - DateTimeOffset.UtcNow;
            if (remaining <= TimeSpan.Zero) break;
            await Task.Delay(remaining < TimeSpan.FromSeconds(15) ? remaining : TimeSpan.FromSeconds(15), cancellationToken);
        }

        throw new TimeoutException($"ECS service '{serviceName}' did not reach the required running-task, healthy-target, and application-endpoint state within 20 minutes. The stack remains in AWS with termination protection; inspect its ECS events and target group before retrying. Endpoint checked: {healthUri}");
    }

    private static string GetOutput(IReadOnlyDictionary<string, string> outputs, string key)
    {
        if (!outputs.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"CloudFormation completed without the expected '{key}' output.");
        return value;
    }

    private const string Template = """
    {
      "AWSTemplateFormatVersion": "2010-09-09",
      "Description": "Creates an ECS Fargate service in private subnets behind an internet-facing Application Load Balancer.",
      "Parameters": {
        "ProjectName": { "Type": "String", "AllowedPattern": "^[a-z][a-z0-9-]{1,23}$" },
        "ImageUri": { "Type": "String", "MinLength": 1 },
        "ContainerPort": { "Type": "Number", "MinValue": 1, "MaxValue": 65535 },
        "DesiredTaskCount": { "Type": "Number", "MinValue": 0, "MaxValue": 10, "Default": 1 },
        "HealthCheckPath": { "Type": "String", "Default": "/", "AllowedPattern": "^/.*$" },
        "VpcId": { "Type": "AWS::EC2::VPC::Id" },
        "PublicSubnetIds": { "Type": "List<AWS::EC2::Subnet::Id>" },
        "PrivateSubnetIds": { "Type": "List<AWS::EC2::Subnet::Id>" },
        "TlsCertificateArn": { "Type": "String", "Default": "" }
      },
      "Conditions": {
        "HasCertificate": { "Fn::Not": [ { "Fn::Equals": [ { "Ref": "TlsCertificateArn" }, "" ] } ] }
      },
      "Resources": {
        "Cluster": { "Type": "AWS::ECS::Cluster", "Properties": { "ClusterName": { "Fn::Sub": "${ProjectName}-cluster" }, "ClusterSettings": [ { "Name": "containerInsights", "Value": "enabled" } ] } },
        "LogGroup": { "Type": "AWS::Logs::LogGroup", "Properties": { "LogGroupName": { "Fn::Sub": "/ecs/${ProjectName}" }, "RetentionInDays": 30 } },
        "ExecutionRole": { "Type": "AWS::IAM::Role", "Properties": { "AssumeRolePolicyDocument": { "Version": "2012-10-17", "Statement": [ { "Effect": "Allow", "Principal": { "Service": [ "ecs-tasks.amazonaws.com" ] }, "Action": [ "sts:AssumeRole" ] } ] }, "ManagedPolicyArns": [ "arn:aws:iam::aws:policy/service-role/AmazonECSTaskExecutionRolePolicy" ] } },
        "LoadBalancerSecurityGroup": { "Type": "AWS::EC2::SecurityGroup", "Properties": { "GroupDescription": "Public HTTP and HTTPS access to the application load balancer", "VpcId": { "Ref": "VpcId" }, "SecurityGroupIngress": [ { "IpProtocol": "tcp", "FromPort": 80, "ToPort": 80, "CidrIp": "0.0.0.0/0" }, { "IpProtocol": "tcp", "FromPort": 443, "ToPort": 443, "CidrIp": "0.0.0.0/0" } ], "SecurityGroupEgress": [ { "IpProtocol": "-1", "CidrIp": "0.0.0.0/0" } ] } },
        "TaskSecurityGroup": { "Type": "AWS::EC2::SecurityGroup", "Properties": { "GroupDescription": "Only the load balancer can reach the application task", "VpcId": { "Ref": "VpcId" }, "SecurityGroupIngress": [ { "IpProtocol": "tcp", "FromPort": { "Ref": "ContainerPort" }, "ToPort": { "Ref": "ContainerPort" }, "SourceSecurityGroupId": { "Fn::GetAtt": [ "LoadBalancerSecurityGroup", "GroupId" ] } } ], "SecurityGroupEgress": [ { "IpProtocol": "-1", "CidrIp": "0.0.0.0/0" } ] } },
        "LoadBalancer": { "Type": "AWS::ElasticLoadBalancingV2::LoadBalancer", "Properties": { "Name": { "Fn::Sub": "${ProjectName}-alb" }, "Scheme": "internet-facing", "Type": "application", "Subnets": { "Ref": "PublicSubnetIds" }, "SecurityGroups": [ { "Fn::GetAtt": [ "LoadBalancerSecurityGroup", "GroupId" ] } ] } },
        "TargetGroup": { "Type": "AWS::ElasticLoadBalancingV2::TargetGroup", "Properties": { "Name": { "Fn::Sub": "${ProjectName}-targets" }, "VpcId": { "Ref": "VpcId" }, "Port": { "Ref": "ContainerPort" }, "Protocol": "HTTP", "TargetType": "ip", "HealthCheckEnabled": true, "HealthCheckProtocol": "HTTP", "HealthCheckPath": { "Ref": "HealthCheckPath" }, "Matcher": { "HttpCode": "200-399" }, "HealthyThresholdCount": 2, "UnhealthyThresholdCount": 4 } },
        "HttpListener": { "Type": "AWS::ElasticLoadBalancingV2::Listener", "Properties": { "LoadBalancerArn": { "Ref": "LoadBalancer" }, "Port": 80, "Protocol": "HTTP", "DefaultActions": { "Fn::If": [ "HasCertificate", [ { "Type": "redirect", "RedirectConfig": { "Protocol": "HTTPS", "Port": "443", "StatusCode": "HTTP_301" } } ], [ { "Type": "forward", "TargetGroupArn": { "Ref": "TargetGroup" } } ] ] } } },
        "HttpsListener": { "Condition": "HasCertificate", "Type": "AWS::ElasticLoadBalancingV2::Listener", "Properties": { "LoadBalancerArn": { "Ref": "LoadBalancer" }, "Port": 443, "Protocol": "HTTPS", "Certificates": [ { "CertificateArn": { "Ref": "TlsCertificateArn" } } ], "DefaultActions": [ { "Type": "forward", "TargetGroupArn": { "Ref": "TargetGroup" } } ] } },
        "TaskDefinition": { "Type": "AWS::ECS::TaskDefinition", "Properties": { "Family": { "Fn::Sub": "${ProjectName}-task" }, "Cpu": "256", "Memory": "512", "NetworkMode": "awsvpc", "RequiresCompatibilities": [ "FARGATE" ], "ExecutionRoleArn": { "Fn::GetAtt": [ "ExecutionRole", "Arn" ] }, "ContainerDefinitions": [ { "Name": { "Ref": "ProjectName" }, "Image": { "Ref": "ImageUri" }, "Essential": true, "PortMappings": [ { "ContainerPort": { "Ref": "ContainerPort" }, "Protocol": "tcp" } ], "LogConfiguration": { "LogDriver": "awslogs", "Options": { "awslogs-group": { "Ref": "LogGroup" }, "awslogs-region": { "Ref": "AWS::Region" }, "awslogs-stream-prefix": "app" } } } ] } },
        "Service": { "Type": "AWS::ECS::Service", "DependsOn": [ "HttpListener" ], "Properties": { "ServiceName": { "Fn::Sub": "${ProjectName}-service" }, "Cluster": { "Ref": "Cluster" }, "LaunchType": "FARGATE", "DesiredCount": { "Ref": "DesiredTaskCount" }, "TaskDefinition": { "Ref": "TaskDefinition" }, "DeploymentConfiguration": { "MinimumHealthyPercent": 100, "MaximumPercent": 200, "DeploymentCircuitBreaker": { "Enable": true, "Rollback": true } }, "NetworkConfiguration": { "AwsvpcConfiguration": { "AssignPublicIp": "DISABLED", "Subnets": { "Ref": "PrivateSubnetIds" }, "SecurityGroups": [ { "Fn::GetAtt": [ "TaskSecurityGroup", "GroupId" ] } ] } }, "LoadBalancers": [ { "ContainerName": { "Ref": "ProjectName" }, "ContainerPort": { "Ref": "ContainerPort" }, "TargetGroupArn": { "Ref": "TargetGroup" } } ] } }
      },
      "Outputs": {
        "LoadBalancerDnsName": { "Value": { "Fn::GetAtt": [ "LoadBalancer", "DNSName" ] } },
        "ServiceUrl": { "Value": { "Fn::If": [ "HasCertificate", { "Fn::Sub": "https://${LoadBalancer.DNSName}" }, { "Fn::Sub": "http://${LoadBalancer.DNSName}" } ] } },
        "EcsClusterName": { "Value": { "Ref": "Cluster" } },
        "EcsServiceName": { "Value": { "Fn::GetAtt": [ "Service", "Name" ] } },
        "TargetGroupArn": { "Value": { "Ref": "TargetGroup" } }
      }
    }
    """;
}
