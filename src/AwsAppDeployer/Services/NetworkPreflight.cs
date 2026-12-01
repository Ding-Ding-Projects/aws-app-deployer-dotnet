using Amazon.EC2.Model;
using AwsAppDeployer.Models;

namespace AwsAppDeployer.Services;

public sealed class NetworkPreflight
{
    private const int SubnetRequestBatchSize = 100;

    public async Task ValidateAsync(
        AwsSession session,
        DeploymentPlan plan,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var requestedIds = plan.PublicSubnetIds.Concat(plan.PrivateSubnetIds).ToArray();
        var subnets = await DescribeSubnetsAsync(session, requestedIds, cancellationToken);
        var byId = subnets.ToDictionary(subnet => subnet.SubnetId, StringComparer.OrdinalIgnoreCase);

        foreach (var subnetId in requestedIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!byId.TryGetValue(subnetId, out var subnet))
                throw new InvalidOperationException($"Subnet '{subnetId}' was not returned by the selected AWS account and region. No deployment stack was created.");
            if (!string.Equals(subnet.State?.Value, "available", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Subnet '{subnetId}' is in state '{subnet.State?.Value ?? "unknown"}', not 'available'. No deployment stack was created.");
            if (!string.Equals(subnet.VpcId, plan.VpcId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Subnet '{subnetId}' belongs to VPC '{subnet.VpcId}', not the selected VPC '{plan.VpcId}'. No deployment stack was created.");
            if (string.IsNullOrWhiteSpace(subnet.AvailabilityZoneId) && string.IsNullOrWhiteSpace(subnet.AvailabilityZone))
                throw new InvalidOperationException($"Subnet '{subnetId}' has no Availability Zone value in the AWS response. No deployment stack was created.");
        }

        RequireAvailabilityZoneSpread(plan.PublicSubnetIds, byId, "public load-balancer");
        RequireAvailabilityZoneSpread(plan.PrivateSubnetIds, byId, "private Fargate task");

        var routeTables = await DescribeVpcRouteTablesAsync(session, plan.VpcId, cancellationToken);
        foreach (var subnetId in plan.PublicSubnetIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var routeTable = ResolveEffectiveRouteTable(subnetId, routeTables);
            var hasActiveInternetGatewayRoute = routeTable.Routes.Any(route =>
                string.Equals(route.DestinationCidrBlock, "0.0.0.0/0", StringComparison.Ordinal) &&
                route.GatewayId?.StartsWith("igw-", StringComparison.OrdinalIgnoreCase) == true &&
                string.Equals(route.State?.Value, "active", StringComparison.OrdinalIgnoreCase));
            if (!hasActiveInternetGatewayRoute)
                throw new InvalidOperationException($"Public subnet '{subnetId}' has no active 0.0.0.0/0 route to an internet gateway in its effective route table '{routeTable.RouteTableId}'. No deployment stack was created.");
        }
    }

    private static async Task<List<Subnet>> DescribeSubnetsAsync(
        AwsSession session,
        IReadOnlyList<string> subnetIds,
        CancellationToken cancellationToken)
    {
        using var ec2 = session.CreateEc2Client();
        var results = new List<Subnet>(subnetIds.Count);
        foreach (var batch in subnetIds.Chunk(SubnetRequestBatchSize))
        {
            string? nextToken = null;
            do
            {
                cancellationToken.ThrowIfCancellationRequested();
                var response = await ec2.DescribeSubnetsAsync(new DescribeSubnetsRequest
                {
                    SubnetIds = batch.ToList(),
                    NextToken = nextToken
                }, cancellationToken);
                results.AddRange(response.Subnets);
                nextToken = response.NextToken;
            }
            while (!string.IsNullOrWhiteSpace(nextToken));
        }

        return results;
    }

    private static async Task<List<RouteTable>> DescribeVpcRouteTablesAsync(
        AwsSession session,
        string vpcId,
        CancellationToken cancellationToken)
    {
        using var ec2 = session.CreateEc2Client();
        var results = new List<RouteTable>();
        string? nextToken = null;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await ec2.DescribeRouteTablesAsync(new DescribeRouteTablesRequest
            {
                Filters = [new Filter { Name = "vpc-id", Values = [vpcId] }],
                NextToken = nextToken
            }, cancellationToken);
            results.AddRange(response.RouteTables);
            nextToken = response.NextToken;
        }
        while (!string.IsNullOrWhiteSpace(nextToken));

        return results;
    }

    private static void RequireAvailabilityZoneSpread(
        IReadOnlyList<string> subnetIds,
        IReadOnlyDictionary<string, Subnet> byId,
        string subnetRole)
    {
        var zoneCount = subnetIds
            .Select(id => GetAvailabilityZoneKey(byId[id]))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        if (zoneCount < 2)
            throw new InvalidOperationException($"Choose {subnetRole} subnets in at least two different Availability Zones; the selected subnet IDs resolve to {zoneCount} zone(s). No deployment stack was created.");
    }

    private static string GetAvailabilityZoneKey(Subnet subnet) =>
        !string.IsNullOrWhiteSpace(subnet.AvailabilityZoneId)
            ? subnet.AvailabilityZoneId
            : subnet.AvailabilityZone ?? string.Empty;

    private static RouteTable ResolveEffectiveRouteTable(string subnetId, IReadOnlyList<RouteTable> routeTables)
    {
        var explicitAssociations = routeTables
            .SelectMany(table => table.Associations
                .Where(association => string.Equals(association.SubnetId, subnetId, StringComparison.OrdinalIgnoreCase))
                .Select(association => (Table: table, Association: association)))
            .ToArray();

        if (explicitAssociations.Length > 1)
            throw new InvalidOperationException($"Subnet '{subnetId}' has multiple explicit route-table associations. No deployment stack was created.");

        if (explicitAssociations.Length == 1)
        {
            var (table, association) = explicitAssociations[0];
            if (!string.Equals(association.AssociationState?.State?.Value, "associated", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Subnet '{subnetId}' has an explicit route-table association that is not active. No deployment stack was created.");
            return table;
        }

        var mainAssociations = routeTables
            .SelectMany(table => table.Associations
                .Where(association => association.Main == true)
                .Select(association => (Table: table, Association: association)))
            .ToArray();
        if (mainAssociations.Length != 1)
            throw new InvalidOperationException($"Subnet '{subnetId}' has no explicit route-table association and the selected VPC does not expose exactly one main route table. No deployment stack was created.");

        var (mainTable, mainAssociation) = mainAssociations[0];
        if (!string.Equals(mainAssociation.AssociationState?.State?.Value, "associated", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Subnet '{subnetId}' inherits a main route table whose association is not active. No deployment stack was created.");
        return mainTable;
    }
}
