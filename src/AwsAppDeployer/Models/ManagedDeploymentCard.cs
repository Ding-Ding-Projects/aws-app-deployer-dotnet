namespace AwsAppDeployer.Models;

public sealed record ManagedDeploymentCard(
    ManagedDeployment Deployment,
    string LiveStatus,
    string LiveDetails,
    bool CanStart,
    bool CanStop,
    bool CanRestart,
    bool CanUpdate,
    bool CanDuplicate,
    bool CanRetrieveLogs,
    bool CanRemove,
    bool StackDeletionConfirmed)
{
    public string DisplayName => Deployment.DisplayName;
    public string ProfileName => Deployment.ProfileName;
    public string Region => Deployment.Region;
    public string ServiceUrl => Deployment.ServiceUrl;
    public DateTimeOffset VerifiedAtUtc => Deployment.VerifiedAtUtc;
    public int RunningTaskCount => Deployment.RunningTaskCount;
}
