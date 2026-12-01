namespace AwsAppDeployer.Models;

public sealed record ManagedDeploymentInspection(
    ManagedDeployment Deployment,
    string StackStatus,
    string ServiceStatus,
    bool TerminationProtectionEnabled,
    int CurrentDesiredTaskCount,
    int RunningTaskCount,
    int PendingTaskCount,
    int HealthyTargetCount,
    int? ApplicationHealthStatusCode,
    string LogGroupName,
    DateTimeOffset CheckedAtUtc);
