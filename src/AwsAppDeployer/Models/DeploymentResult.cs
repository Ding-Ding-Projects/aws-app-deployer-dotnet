namespace AwsAppDeployer.Models;

public sealed record DeploymentResult(
    string StackName,
    string CloudFormationStackId,
    string ServiceUrl,
    string EcsClusterName,
    string EcsServiceName,
    string TargetGroupArn,
    int DesiredTaskCount,
    int RunningTaskCount,
    int HealthyTargetCount,
    int ApplicationHealthStatusCode,
    DateTimeOffset VerifiedAtUtc);
