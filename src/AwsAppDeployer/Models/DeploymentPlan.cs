namespace AwsAppDeployer.Models;

public sealed record DeploymentPlan(
    string StackName,
    string ProjectName,
    string ImageUri,
    int ContainerPort,
    int DesiredTaskCount,
    string HealthCheckPath,
    string VpcId,
    IReadOnlyList<string> PublicSubnetIds,
    IReadOnlyList<string> PrivateSubnetIds,
    string TlsCertificateArn)
{
    public void ValidateForDeployment()
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(ProjectName, "^[a-z][a-z0-9-]{1,23}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new InvalidOperationException("Choose an application name with 2 to 24 lowercase letters, numbers, or hyphens, starting with a letter.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(StackName, "^[A-Za-z][A-Za-z0-9-]{0,127}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new InvalidOperationException("The deployment stack name contains unsupported characters.");
        if (string.IsNullOrWhiteSpace(ImageUri) || ImageUri.Any(char.IsWhiteSpace))
            throw new InvalidOperationException("Publish an image to ECR before deploying.");
        if (ContainerPort is < 1 or > 65535)
            throw new InvalidOperationException("Container port must be between 1 and 65535.");
        if (DesiredTaskCount is < 1 or > 10)
            throw new InvalidOperationException("Desired task count must be between 1 and 10.");
        if (!HealthCheckPath.StartsWith("/", StringComparison.Ordinal))
            throw new InvalidOperationException("Health check path must start with '/'.");
        if (string.IsNullOrWhiteSpace(VpcId))
            throw new InvalidOperationException("Enter the VPC ID for the public load balancer and private tasks.");
        if (PublicSubnetIds.Count < 2)
            throw new InvalidOperationException("Choose at least two public subnets in different Availability Zones for the load balancer.");
        if (PrivateSubnetIds.Count < 2)
            throw new InvalidOperationException("Choose at least two private subnets in different Availability Zones for the Fargate tasks.");
        var allSubnetIds = PublicSubnetIds.Concat(PrivateSubnetIds).ToArray();
        if (allSubnetIds.Any(string.IsNullOrWhiteSpace))
            throw new InvalidOperationException("Enter a subnet ID in every public and private subnet entry.");
        if (allSubnetIds.Distinct(StringComparer.OrdinalIgnoreCase).Count() != allSubnetIds.Length)
            throw new InvalidOperationException("Subnet IDs must be unique across the public load-balancer and private task lists.");
        if (!string.IsNullOrWhiteSpace(TlsCertificateArn) && !TlsCertificateArn.StartsWith("arn:", StringComparison.Ordinal))
            throw new InvalidOperationException("The TLS certificate must be an ACM ARN in the selected region.");
    }
}
