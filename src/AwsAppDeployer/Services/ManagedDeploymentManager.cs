using System.Net;
using System.Net.Http;
using Amazon.CloudFormation;
using Amazon.CloudFormation.Model;
using Amazon.CloudWatchLogs.Model;
using Amazon.ECS.Model;
using Amazon.ElasticLoadBalancingV2.Model;
using Amazon.SecurityToken.Model;
using AwsAppDeployer.Models;
using InvalidOperationException = System.InvalidOperationException;
using Task = System.Threading.Tasks.Task;

namespace AwsAppDeployer.Services;

public sealed class ManagedDeploymentManager
{
    private static readonly TimeSpan OperationTimeout = TimeSpan.FromMinutes(20);
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(12);

    public async Task<ManagedDeploymentInspection> InspectAsync(
        AwsSession session,
        ManagedDeployment deployment,
        CancellationToken cancellationToken)
    {
        var owned = await EnsureOwnedAsync(session, deployment, cancellationToken);
        var service = owned.Service;
        using var loadBalancing = session.CreateLoadBalancingClient();
        var targetResponse = await loadBalancing.DescribeTargetHealthAsync(new DescribeTargetHealthRequest
        {
            TargetGroupArn = deployment.TargetGroupArn
        }, cancellationToken);
        var healthyTargets = targetResponse.TargetHealthDescriptions.Count(target =>
            string.Equals(target.TargetHealth?.State?.Value, "healthy", StringComparison.OrdinalIgnoreCase));

        int? applicationStatus = null;
        var desiredCount = service.DesiredCount ?? 0;
        var runningCount = service.RunningCount ?? 0;
        var pendingCount = service.PendingCount ?? 0;
        if (desiredCount > 0 && runningCount >= desiredCount && pendingCount == 0 && healthyTargets >= desiredCount)
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            var uri = new UriBuilder(deployment.ServiceUrl)
            {
                Path = deployment.HealthCheckPath,
                Query = string.Empty,
                Fragment = string.Empty
            }.Uri;
            try
            {
                using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                applicationStatus = (int)response.StatusCode;
            }
            catch (HttpRequestException)
            {
                applicationStatus = null;
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                applicationStatus = null;
            }
        }

        return new ManagedDeploymentInspection(
            deployment,
            owned.Stack.StackStatus?.Value ?? "UNKNOWN",
            service.Status ?? "UNKNOWN",
            owned.Stack.EnableTerminationProtection == true,
            desiredCount,
            runningCount,
            pendingCount,
            healthyTargets,
            applicationStatus,
            owned.LogGroupName,
            DateTimeOffset.UtcNow);
    }

    public async Task<bool> IsStackDeletionConfirmedAsync(
        AwsSession session,
        ManagedDeployment deployment,
        CancellationToken cancellationToken)
    {
        await VerifyAccountAndRegionAsync(session, deployment, cancellationToken);
        using var cloudFormation = session.CreateCloudFormationClient();
        try
        {
            var response = await cloudFormation.DescribeStacksAsync(new DescribeStacksRequest { StackName = deployment.Id }, cancellationToken);
            var stack = response.Stacks.SingleOrDefault();
            if (stack is null) return true;
            if (!string.Equals(stack.StackId, deployment.Id, StringComparison.Ordinal))
                throw new InvalidOperationException("The CloudFormation response did not match the exact saved stack identifier.");
            return string.Equals(stack.StackStatus?.Value, "DELETE_COMPLETE", StringComparison.OrdinalIgnoreCase);
        }
        catch (AmazonCloudFormationException exception) when (exception.ErrorCode == "ValidationError")
        {
            return true;
        }
    }

    public async Task<ManagedDeploymentInspection> StartAsync(
        AwsSession session,
        ManagedDeployment deployment,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        var before = await InspectAsync(session, deployment, cancellationToken);
        if (!CanStart(before)) throw new InvalidOperationException("This recorded service is not in a verified stopped state. Refresh its live state before starting it.");
        if (deployment.ResumeTaskCount is < 1 or > 10) throw new InvalidOperationException("The saved restart task count is outside the supported range. No AWS change was made.");

        await UpdateDesiredCountAsync(session, deployment, deployment.ResumeTaskCount, output, cancellationToken);
        output($"Requested {deployment.ResumeTaskCount} tasks for the recorded service. Waiting for live service health.");
        return await WaitForHealthyAsync(session, deployment, deployment.ResumeTaskCount, output, cancellationToken);
    }

    public async Task<ManagedDeploymentInspection> StopAsync(
        AwsSession session,
        ManagedDeployment deployment,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        var before = await InspectAsync(session, deployment, cancellationToken);
        if (!CanStop(before)) throw new InvalidOperationException("This recorded service is not in a verified running state. Refresh its live state before stopping it.");

        await UpdateDesiredCountAsync(session, deployment, 0, output, cancellationToken);
        output("Requested zero running tasks for the recorded service. Waiting for tasks to stop.");
        return await WaitForStoppedAsync(session, deployment, output, cancellationToken);
    }

    public async Task<ManagedDeploymentInspection> RestartAsync(
        AwsSession session,
        ManagedDeployment deployment,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        var before = await InspectAsync(session, deployment, cancellationToken);
        if (!CanRestart(before)) throw new InvalidOperationException("This recorded service is not in a verified steady running state. Refresh its live state before restarting it.");
        if (deployment.ResumeTaskCount is < 1 or > 10) throw new InvalidOperationException("The saved restart task count is outside the supported range. No AWS change was made.");

        await UpdateDesiredCountAsync(session, deployment, 0, output, cancellationToken);
        output("Restart step 1 of 2: requested zero tasks and waiting for them to stop.");
        await WaitForStoppedAsync(session, deployment, output, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await UpdateDesiredCountAsync(session, deployment, deployment.ResumeTaskCount, output, cancellationToken);
        output($"Restart step 2 of 2: requested {deployment.ResumeTaskCount} tasks. Waiting for live service health.");
        return await WaitForHealthyAsync(session, deployment, deployment.ResumeTaskCount, output, cancellationToken);
    }

    public async Task<ManagedDeploymentInspection> UpdateImageAsync(
        AwsSession session,
        ManagedDeployment deployment,
        string imageUri,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(imageUri) || imageUri.Contains(' '))
            throw new InvalidOperationException("Publish or select a valid image reference before updating this deployment.");
        var before = await InspectAsync(session, deployment, cancellationToken);
        if (!IsStableAndOwned(before) || !string.Equals(before.ServiceStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase) ||
            before.CurrentDesiredTaskCount <= 0 || before.RunningTaskCount < before.CurrentDesiredTaskCount || before.PendingTaskCount != 0)
            throw new InvalidOperationException("The recorded stack and service must be active, stable, and at steady desired capacity before updating the image. Refresh live state and retry.");
        if (string.Equals(imageUri, deployment.ImageUri, StringComparison.Ordinal))
            throw new InvalidOperationException("The selected image is the same as the recorded image. No AWS change was made.");

        var plan = ToPlan(deployment, imageUri, before.CurrentDesiredTaskCount);
        plan.ValidateForDeployment();
        using var cloudFormation = session.CreateCloudFormationClient();
        output("Submitting an update to the validated catalog-owned CloudFormation stack.");
        try
        {
            await cloudFormation.UpdateStackAsync(new UpdateStackRequest
            {
                StackName = deployment.Id,
                TemplateBody = new LoadBalancedStack().BuildTemplate(),
                Capabilities = ["CAPABILITY_IAM"],
                Parameters = BuildParameters(plan)
            }, cancellationToken);
        }
        catch (AmazonCloudFormationException exception) when (exception.Message.Contains("No updates are to be performed", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("CloudFormation reported no changes for the selected image. The saved deployment record was left unchanged.", exception);
        }

        await WaitForStackUpdateAsync(session, deployment, output, cancellationToken);
        output("CloudFormation update completed. Checking the recorded ECS service, target group, and endpoint.");
        return await WaitForHealthyAsync(session, deployment with { ImageUri = imageUri }, before.CurrentDesiredTaskCount, output, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> RetrieveRecentLogsAsync(
        AwsSession session,
        ManagedDeployment deployment,
        CancellationToken cancellationToken)
    {
        var owned = await EnsureOwnedAsync(session, deployment, cancellationToken);
        if (!IsStableStackStatus(owned.Stack.StackStatus?.Value))
            throw new InvalidOperationException("The recorded stack is changing. Recent logs are unavailable until it reaches a stable state.");
        using var logs = session.CreateCloudWatchLogsClient();
        var request = new FilterLogEventsRequest
        {
            LogGroupName = owned.LogGroupName,
            LogStreamNamePrefix = "app/",
            StartTime = DateTimeOffset.UtcNow.AddHours(-1).ToUnixTimeMilliseconds(),
            Limit = 100
        };
        var entries = new List<(long Timestamp, string Message)>();
        for (var page = 0; page < 5; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await logs.FilterLogEventsAsync(request, cancellationToken);
            entries.AddRange(response.Events
                .Where(item => item.Timestamp.HasValue)
                .Select(item => (item.Timestamp!.Value, item.Message ?? string.Empty)));
            if (string.IsNullOrWhiteSpace(response.NextToken) || response.NextToken == request.NextToken) break;
            request.NextToken = response.NextToken;
        }

        return entries.OrderBy(item => item.Timestamp)
            .TakeLast(500)
            .Select(item => $"{DateTimeOffset.FromUnixTimeMilliseconds(item.Timestamp):yyyy-MM-dd HH:mm:ss zzz}  {item.Message}")
            .ToArray();
    }

    public async Task DeleteOwnedStackAsync(
        AwsSession session,
        ManagedDeployment deployment,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        var owned = await EnsureOwnedAsync(session, deployment, cancellationToken);
        if (!IsStableStackStatus(owned.Stack.StackStatus?.Value))
            throw new InvalidOperationException("The recorded CloudFormation stack is not in a stable state. No deletion was requested.");

        using var cloudFormation = session.CreateCloudFormationClient();
        var protectionWasEnabled = owned.Stack.EnableTerminationProtection == true;
        var deleteSubmitted = false;
        try
        {
            if (protectionWasEnabled)
            {
                output("Disabling termination protection only for the validated recorded stack.");
                await cloudFormation.UpdateTerminationProtectionAsync(new UpdateTerminationProtectionRequest
                {
                    StackName = deployment.Id,
                    EnableTerminationProtection = false
                }, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            output("Requesting deletion of the validated recorded CloudFormation stack.");
            await cloudFormation.DeleteStackAsync(new DeleteStackRequest { StackName = deployment.Id }, cancellationToken);
            deleteSubmitted = true;
        }
        finally
        {
            if (!deleteSubmitted && protectionWasEnabled)
            {
                try
                {
                    await cloudFormation.UpdateTerminationProtectionAsync(new UpdateTerminationProtectionRequest
                    {
                        StackName = deployment.Id,
                        EnableTerminationProtection = true
                    }, CancellationToken.None);
                }
                catch
                {
                    output("Termination protection could not be restored automatically. Inspect the recorded stack before retrying removal.");
                }
            }
        }

        var deadline = DateTimeOffset.UtcNow.AddMinutes(30);
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var response = await cloudFormation.DescribeStacksAsync(new DescribeStacksRequest { StackName = deployment.Id }, cancellationToken);
                var stack = response.Stacks.SingleOrDefault();
                if (stack is null || string.Equals(stack.StackStatus?.Value, "DELETE_COMPLETE", StringComparison.OrdinalIgnoreCase)) return;
                var status = stack.StackStatus?.Value ?? "UNKNOWN";
                output($"Recorded stack deletion state: {status}.");
                if (string.Equals(status, "DELETE_FAILED", StringComparison.OrdinalIgnoreCase))
                {
                    if (protectionWasEnabled)
                    {
                        try
                        {
                            await cloudFormation.UpdateTerminationProtectionAsync(new UpdateTerminationProtectionRequest
                            {
                                StackName = deployment.Id,
                                EnableTerminationProtection = true
                            }, CancellationToken.None);
                        }
                        catch
                        {
                            output("Stack deletion failed and termination protection could not be restored. The local record was retained; inspect the stack before retrying.");
                        }
                    }
                    throw new InvalidOperationException($"Stack deletion stopped in {status}. The local catalog record was retained. Review stack events before retrying.");
                }
            }
            catch (AmazonCloudFormationException exception) when (exception.ErrorCode == "ValidationError")
            {
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
        }

        throw new TimeoutException("Stack deletion has not been confirmed after 30 minutes. The local catalog record was retained; inspect the stack before retrying.");
    }

    public static ManagedDeploymentCard ToCard(ManagedDeploymentInspection inspection, bool hasNewImage)
    {
        var stable = IsStableAndOwned(inspection);
        var active = string.Equals(inspection.ServiceStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase);
        var healthy = inspection.ApplicationHealthStatusCode is >= 200 and <= 399;
        var fullyStopped = inspection.CurrentDesiredTaskCount == 0 && inspection.RunningTaskCount == 0 && inspection.PendingTaskCount == 0;
        var state = fullyStopped
            ? "Stopped"
            : inspection.CurrentDesiredTaskCount == 0
                ? "Stopping"
            : healthy
                ? "Healthy"
                : "Running, health not verified";
        var details = $"Stack {inspection.StackStatus}; service {inspection.ServiceStatus}; " +
                      $"{inspection.RunningTaskCount}/{inspection.CurrentDesiredTaskCount} tasks running, " +
                      $"{inspection.PendingTaskCount} pending, {inspection.HealthyTargetCount} healthy targets; " +
                      (inspection.ApplicationHealthStatusCode is int code ? $"endpoint HTTP {code}" : "endpoint response unavailable") +
                      $". Checked {inspection.CheckedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss zzz}.";
        return new ManagedDeploymentCard(
            inspection.Deployment,
            state,
            details,
            stable && active && fullyStopped,
            stable && active && inspection.CurrentDesiredTaskCount > 0,
            CanRestart(inspection),
            stable && active && inspection.CurrentDesiredTaskCount > 0 && inspection.RunningTaskCount >= inspection.CurrentDesiredTaskCount && inspection.PendingTaskCount == 0 && hasNewImage,
            stable && active && (fullyStopped || (inspection.CurrentDesiredTaskCount > 0 && inspection.RunningTaskCount >= inspection.CurrentDesiredTaskCount && inspection.PendingTaskCount == 0)),
            stable,
            stable,
            false);
    }

    private async Task<ManagedDeploymentInspection> WaitForHealthyAsync(
        AwsSession session,
        ManagedDeployment deployment,
        int expectedCount,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow.Add(OperationTimeout);
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var inspection = await InspectAsync(session, deployment, cancellationToken);
            output($"Live service state: {inspection.RunningTaskCount}/{expectedCount} tasks, {inspection.HealthyTargetCount} healthy targets, {inspection.PendingTaskCount} pending.");
            if (inspection.CurrentDesiredTaskCount == expectedCount &&
                inspection.RunningTaskCount >= expectedCount &&
                inspection.PendingTaskCount == 0 &&
                inspection.HealthyTargetCount >= expectedCount &&
                inspection.ApplicationHealthStatusCode is >= 200 and <= 399)
                return inspection;
            await Task.Delay(PollInterval, cancellationToken);
        }

        throw new TimeoutException("The requested service state did not become healthy within 20 minutes. The catalog was not updated; refresh live state before retrying.");
    }

    private async Task<ManagedDeploymentInspection> WaitForStoppedAsync(
        AwsSession session,
        ManagedDeployment deployment,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow.Add(OperationTimeout);
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var inspection = await InspectAsync(session, deployment, cancellationToken);
            output($"Stop state: {inspection.RunningTaskCount} running tasks, {inspection.PendingTaskCount} pending.");
            if (inspection.CurrentDesiredTaskCount == 0 && inspection.RunningTaskCount == 0 && inspection.PendingTaskCount == 0)
                return inspection;
            await Task.Delay(PollInterval, cancellationToken);
        }

        throw new TimeoutException("The service did not reach zero running and pending tasks within 20 minutes. The local catalog was not updated; refresh live state before retrying.");
    }

    private async Task UpdateDesiredCountAsync(
        AwsSession session,
        ManagedDeployment deployment,
        int desiredCount,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        if (desiredCount is < 0 or > 10) throw new InvalidOperationException("The requested task count is outside the supported range.");
        var before = await EnsureOwnedAsync(session, deployment, cancellationToken);
        if (!IsStableStackStatus(before.Stack.StackStatus?.Value)) throw new InvalidOperationException("The recorded stack is not stable. No change was submitted.");
        await UpdateStackAsync(session, deployment, deployment.ImageUri, desiredCount, output, cancellationToken);
    }

    private async Task UpdateStackAsync(
        AwsSession session,
        ManagedDeployment deployment,
        string imageUri,
        int desiredCount,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        using var cloudFormation = session.CreateCloudFormationClient();
        var plan = ToPlan(deployment, imageUri, desiredCount == 0 ? Math.Max(deployment.ResumeTaskCount, 1) : desiredCount);
        await cloudFormation.UpdateStackAsync(new UpdateStackRequest
        {
            StackName = deployment.Id,
            TemplateBody = new LoadBalancedStack().BuildTemplate(),
            Capabilities = ["CAPABILITY_IAM"],
            Parameters = BuildParameters(plan, desiredCount)
        }, cancellationToken);
        var deadline = DateTimeOffset.UtcNow.AddMinutes(30);
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await cloudFormation.DescribeStacksAsync(new DescribeStacksRequest { StackName = deployment.Id }, cancellationToken);
            var stack = response.Stacks.SingleOrDefault()
                ?? throw new InvalidOperationException("CloudFormation no longer returned the validated stack during update.");
            var status = stack.StackStatus?.Value ?? "UNKNOWN";
            output($"Recorded stack update state: {status}.");
            if (status == "UPDATE_COMPLETE") return;
            if (status is "UPDATE_ROLLBACK_COMPLETE" or "UPDATE_ROLLBACK_FAILED" or "UPDATE_FAILED")
                throw new InvalidOperationException($"The recorded stack update ended in {status}. The local deployment record was preserved; refresh live state before retrying.");
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
        }

        throw new TimeoutException("The recorded stack update has not completed after 30 minutes. CloudFormation may continue; the local catalog record was preserved.");
    }

    private async Task WaitForStackUpdateAsync(
        AwsSession session,
        ManagedDeployment deployment,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        using var cloudFormation = session.CreateCloudFormationClient();
        var deadline = DateTimeOffset.UtcNow.AddMinutes(30);
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await cloudFormation.DescribeStacksAsync(new DescribeStacksRequest { StackName = deployment.Id }, cancellationToken);
            var stack = response.Stacks.SingleOrDefault()
                ?? throw new InvalidOperationException("CloudFormation no longer returned the validated stack during update.");
            var status = stack.StackStatus?.Value ?? "UNKNOWN";
            output($"Recorded stack image update state: {status}.");
            if (status == "UPDATE_COMPLETE") return;
            if (status is "UPDATE_ROLLBACK_COMPLETE" or "UPDATE_ROLLBACK_FAILED" or "UPDATE_FAILED")
                throw new InvalidOperationException($"The recorded stack image update ended in {status}. The catalog's previous image record was preserved.");
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
        }

        throw new TimeoutException("The image update has not completed after 30 minutes. CloudFormation may continue; the catalog's previous image record was preserved.");
    }

    private static List<Parameter> BuildParameters(DeploymentPlan plan, int? desiredCountOverride = null) =>
    [
        new Parameter { ParameterKey = "ProjectName", ParameterValue = plan.ProjectName },
        new Parameter { ParameterKey = "ImageUri", ParameterValue = plan.ImageUri },
        new Parameter { ParameterKey = "ContainerPort", ParameterValue = plan.ContainerPort.ToString(System.Globalization.CultureInfo.InvariantCulture) },
        new Parameter { ParameterKey = "DesiredTaskCount", ParameterValue = (desiredCountOverride ?? plan.DesiredTaskCount).ToString(System.Globalization.CultureInfo.InvariantCulture) },
        new Parameter { ParameterKey = "HealthCheckPath", ParameterValue = plan.HealthCheckPath },
        new Parameter { ParameterKey = "VpcId", ParameterValue = plan.VpcId },
        new Parameter { ParameterKey = "PublicSubnetIds", ParameterValue = string.Join(',', plan.PublicSubnetIds) },
        new Parameter { ParameterKey = "PrivateSubnetIds", ParameterValue = string.Join(',', plan.PrivateSubnetIds) },
        new Parameter { ParameterKey = "TlsCertificateArn", ParameterValue = plan.TlsCertificateArn }
    ];

    private async Task<OwnedServiceContext> EnsureOwnedAsync(
        AwsSession session,
        ManagedDeployment deployment,
        CancellationToken cancellationToken)
    {
        await VerifyAccountAndRegionAsync(session, deployment, cancellationToken);
        using var cloudFormation = session.CreateCloudFormationClient();
        using var ecs = session.CreateEcsClient();
        using var loadBalancing = session.CreateLoadBalancingClient();
        var stackResponse = await cloudFormation.DescribeStacksAsync(new DescribeStacksRequest { StackName = deployment.Id }, cancellationToken);
        var stack = stackResponse.Stacks.SingleOrDefault()
            ?? throw new InvalidOperationException("The exact recorded stack was not found. No resource action was offered.");
        if (!string.Equals(stack.StackId, deployment.Id, StringComparison.Ordinal) ||
            !string.Equals(stack.StackName, deployment.StackName, StringComparison.Ordinal))
            throw new InvalidOperationException("The returned CloudFormation stack identifiers do not match the local record. No resource action was offered.");
        if (!stack.Tags.Any(tag => tag.Key == "ManagedBy" && tag.Value == "AwsAppDeployer") ||
            !stack.Tags.Any(tag => tag.Key == "Project" && tag.Value == deployment.ProjectName))
            throw new InvalidOperationException("The recorded stack ownership tags do not match this application and project. No resource action was offered.");

        var outputs = stack.Outputs.ToDictionary(item => item.OutputKey ?? string.Empty, item => item.OutputValue ?? string.Empty, StringComparer.Ordinal);
        RequireExactOutput(outputs, "EcsClusterName", deployment.EcsClusterName);
        RequireExactOutput(outputs, "EcsServiceName", deployment.EcsServiceName);
        RequireExactOutput(outputs, "TargetGroupArn", deployment.TargetGroupArn);
        RequireExactOutput(outputs, "ServiceUrl", deployment.ServiceUrl);

        var resourcesResponse = await cloudFormation.DescribeStackResourcesAsync(new DescribeStackResourcesRequest { StackName = deployment.Id }, cancellationToken);
        var resources = resourcesResponse.StackResources;
        RequireResource(resources, "Service", "AWS::ECS::Service", deployment.EcsServiceName);
        RequireResource(resources, "TargetGroup", "AWS::ElasticLoadBalancingV2::TargetGroup", deployment.TargetGroupArn);
        var logGroupName = $"/ecs/{deployment.ProjectName}";
        RequireResource(resources, "LogGroup", "AWS::Logs::LogGroup", logGroupName);

        var serviceResponse = await ecs.DescribeServicesAsync(new DescribeServicesRequest
        {
            Cluster = deployment.EcsClusterName,
            Services = [deployment.EcsServiceName]
        }, cancellationToken);
        var failure = serviceResponse.Failures.FirstOrDefault();
        if (failure is not null)
            throw new InvalidOperationException($"ECS could not inspect the recorded service: {failure.Reason ?? failure.Detail ?? "unknown reason"}. No resource action was offered.");
        var service = serviceResponse.Services.SingleOrDefault()
            ?? throw new InvalidOperationException("ECS did not return the recorded service. No resource action was offered.");
        if (!string.Equals(service.ServiceName, deployment.EcsServiceName, StringComparison.Ordinal) ||
            !IdentifierMatches(service.ServiceArn, deployment.EcsServiceName) ||
            !IdentifierMatches(service.ClusterArn, deployment.EcsClusterName))
            throw new InvalidOperationException("The ECS service or cluster identifiers do not match the saved deployment. No resource action was offered.");
        if (!service.LoadBalancers.Any(item =>
                item.TargetGroupArn == deployment.TargetGroupArn &&
                item.ContainerName == deployment.ProjectName &&
                item.ContainerPort == deployment.ContainerPort))
            throw new InvalidOperationException("The recorded ECS service is no longer attached to the saved target group and container. No resource action was offered.");

        var targetGroupResponse = await loadBalancing.DescribeTargetGroupsAsync(new DescribeTargetGroupsRequest
        {
            TargetGroupArns = [deployment.TargetGroupArn]
        }, cancellationToken);
        var targetGroup = targetGroupResponse.TargetGroups.SingleOrDefault()
            ?? throw new InvalidOperationException("The saved target group was not returned. No resource action was offered.");
        if (!string.Equals(targetGroup.TargetGroupArn, deployment.TargetGroupArn, StringComparison.Ordinal) ||
            !string.Equals(targetGroup.VpcId, deployment.VpcId, StringComparison.Ordinal) ||
            !string.Equals(targetGroup.TargetType?.Value, "ip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The target-group identifiers do not match the catalog record. No resource action was offered.");

        return new OwnedServiceContext(stack, service, logGroupName);
    }

    private static async Task VerifyAccountAndRegionAsync(
        AwsSession session,
        ManagedDeployment deployment,
        CancellationToken cancellationToken)
    {
        var segments = deployment.Id.Split(':');
        if (segments.Length < 6 || !string.Equals(segments[2], "cloudformation", StringComparison.Ordinal) ||
            !string.Equals(segments[3], deployment.Region, StringComparison.Ordinal) ||
            !string.Equals(session.RegionName, deployment.Region, StringComparison.Ordinal))
            throw new InvalidOperationException("The saved stack ARN, deployment region, and selected AWS region do not match. No lifecycle action was offered.");

        using var sts = session.CreateStsClient();
        var identity = await sts.GetCallerIdentityAsync(new GetCallerIdentityRequest(), cancellationToken);
        if (!string.Equals(identity.Account, segments[4], StringComparison.Ordinal))
            throw new InvalidOperationException("The selected AWS profile resolves to a different account than the saved stack ARN. No lifecycle action was offered.");
    }

    private static bool IsStableAndOwned(ManagedDeploymentInspection inspection) => IsStableStackStatus(inspection.StackStatus);

    private static bool IsStableStackStatus(string? value) => value is "CREATE_COMPLETE" or "UPDATE_COMPLETE" or "UPDATE_ROLLBACK_COMPLETE";

    private static bool CanStart(ManagedDeploymentInspection inspection) =>
        IsStableAndOwned(inspection) && string.Equals(inspection.ServiceStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase) && inspection.CurrentDesiredTaskCount == 0;

    private static bool CanStop(ManagedDeploymentInspection inspection) =>
        IsStableAndOwned(inspection) && string.Equals(inspection.ServiceStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase) && inspection.CurrentDesiredTaskCount > 0;

    private static bool CanRestart(ManagedDeploymentInspection inspection) =>
        CanStop(inspection) && inspection.RunningTaskCount >= inspection.CurrentDesiredTaskCount && inspection.PendingTaskCount == 0;

    private static DeploymentPlan ToPlan(ManagedDeployment deployment, string imageUri, int desiredTaskCount) => new(
        deployment.StackName,
        deployment.ProjectName,
        imageUri,
        deployment.ContainerPort,
        Math.Max(desiredTaskCount, 1),
        deployment.HealthCheckPath,
        deployment.VpcId,
        deployment.PublicSubnetIds,
        deployment.PrivateSubnetIds,
        deployment.TlsCertificateArn);

    private static void RequireExactOutput(IReadOnlyDictionary<string, string> outputs, string key, string expected)
    {
        if (!outputs.TryGetValue(key, out var value) || !string.Equals(value, expected, StringComparison.Ordinal))
            throw new InvalidOperationException($"CloudFormation output '{key}' does not match the local deployment record. No resource action was offered.");
    }

    private static void RequireResource(IReadOnlyCollection<StackResource> resources, string logicalId, string resourceType, string physicalId)
    {
        if (!resources.Any(resource => resource.LogicalResourceId == logicalId &&
                                       resource.ResourceType == resourceType &&
                                       (string.Equals(resource.PhysicalResourceId, physicalId, StringComparison.Ordinal) ||
                                        (logicalId == "Service" && IdentifierMatches(resource.PhysicalResourceId, physicalId)))))
            throw new InvalidOperationException($"CloudFormation resource '{logicalId}' does not match the saved identifier. No resource action was offered.");
    }

    private static bool IdentifierMatches(string? actual, string expected) =>
        string.Equals(actual, expected, StringComparison.Ordinal) ||
        string.Equals(LastPathSegment(actual), LastPathSegment(expected), StringComparison.Ordinal);

    private static string? LastPathSegment(string? identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier)) return null;
        var slash = identifier.LastIndexOf('/');
        return slash >= 0 ? identifier[(slash + 1)..] : identifier;
    }

    private static bool ArnEndsWith(string? arn, string name) =>
        !string.IsNullOrWhiteSpace(arn) && (arn.EndsWith('/' + name, StringComparison.Ordinal) || arn.EndsWith(':' + name, StringComparison.Ordinal));

    private sealed record OwnedServiceContext(
        Amazon.CloudFormation.Model.Stack Stack,
        Amazon.ECS.Model.Service Service,
        string LogGroupName);
}
