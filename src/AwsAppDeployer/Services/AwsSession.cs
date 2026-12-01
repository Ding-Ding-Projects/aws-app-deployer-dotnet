using Amazon;
using Amazon.Runtime;
using Amazon.Runtime.CredentialManagement;
using Amazon.CloudFormation;
using Amazon.CloudWatchLogs;
using Amazon.ECR;
using Amazon.EC2;
using Amazon.SecurityToken;
using Amazon.ECS;
using Amazon.ElasticLoadBalancingV2;

namespace AwsAppDeployer.Services;

public sealed class AwsSession
{
    private readonly AWSCredentials _credentials;

    private AwsSession(string profileName, string regionName, AWSCredentials credentials)
    {
        ProfileName = profileName;
        RegionName = regionName;
        _credentials = credentials;
        Region = RegionEndpoint.GetBySystemName(regionName);
    }

    public string ProfileName { get; }
    public string RegionName { get; }
    public RegionEndpoint Region { get; }

    public static IReadOnlyList<string> GetProfiles()
    {
        var chain = new CredentialProfileStoreChain();
        return chain.ListProfiles().Select(profile => profile.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static AwsSession Open(string profileName, string regionName)
    {
        if (string.IsNullOrWhiteSpace(profileName))
            throw new InvalidOperationException("Choose a named profile from the local AWS shared credentials or config files.");
        if (string.IsNullOrWhiteSpace(regionName) || !RegionEndpoint.EnumerableAllRegions.Any(region => region.SystemName == regionName))
            throw new InvalidOperationException("Enter a valid AWS region identifier.");

        var chain = new CredentialProfileStoreChain();
        if (!chain.TryGetAWSCredentials(profileName.Trim(), out var credentials))
            throw new InvalidOperationException($"Profile '{profileName.Trim()}' was not found or could not resolve credentials. For IAM Identity Center, sign in with `aws sso login --profile {profileName.Trim()}` and retry.");

        return new AwsSession(profileName.Trim(), regionName.Trim(), credentials);
    }

    public IAmazonECR CreateEcrClient() => new AmazonECRClient(_credentials, Region);
    public IAmazonEC2 CreateEc2Client() => new AmazonEC2Client(_credentials, Region);
    public IAmazonECS CreateEcsClient() => new AmazonECSClient(_credentials, Region);
    public IAmazonElasticLoadBalancingV2 CreateLoadBalancingClient() => new AmazonElasticLoadBalancingV2Client(_credentials, Region);
    public IAmazonCloudFormation CreateCloudFormationClient() => new AmazonCloudFormationClient(_credentials, Region);
    public IAmazonCloudWatchLogs CreateCloudWatchLogsClient() => new AmazonCloudWatchLogsClient(_credentials, Region);
    public IAmazonSecurityTokenService CreateStsClient() => new AmazonSecurityTokenServiceClient(_credentials, Region);
}
