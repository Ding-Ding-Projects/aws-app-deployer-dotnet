using System.IO;
using System.Text.Json;
using AwsAppDeployer.Models;

namespace AwsAppDeployer.Services;

public sealed class DeploymentCatalog
{
    private const int CurrentSchemaVersion = 1;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AwsAppDeployer",
        "deployments.json");

    public async Task<IReadOnlyList<ManagedDeployment>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path)) return Array.Empty<ManagedDeployment>();

        await using var stream = new FileStream(
            _path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            16 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        CatalogFile? catalog;
        try
        {
            catalog = await JsonSerializer.DeserializeAsync<CatalogFile>(stream, JsonOptions, cancellationToken);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The local deployment catalog is invalid. Existing data was preserved.", exception);
        }

        if (catalog?.SchemaVersion != CurrentSchemaVersion || catalog.Entries is null)
            throw new InvalidDataException("The local deployment catalog has an unsupported schema. Existing data was preserved.");

        return catalog.Entries
            .Where(entry => !string.IsNullOrWhiteSpace(entry.Id) && !string.IsNullOrWhiteSpace(entry.StackName))
            .OrderByDescending(entry => entry.VerifiedAtUtc)
            .ToArray();
    }

    public async Task SaveAsync(ManagedDeployment deployment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(deployment);
        var existing = (await LoadAsync(cancellationToken)).ToList();
        var index = existing.FindIndex(item => string.Equals(item.Id, deployment.Id, StringComparison.Ordinal));
        if (index >= 0) existing[index] = deployment;
        else existing.Add(deployment);

        var directory = Path.GetDirectoryName(_path)
            ?? throw new InvalidOperationException("The local deployment catalog path is invalid.");
        Directory.CreateDirectory(directory);

        var temporaryPath = _path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                16 * 1024,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, new CatalogFile(CurrentSchemaVersion, existing), JsonOptions, cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(true);
            }

            File.Move(temporaryPath, _path, true);
        }
        catch
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            throw;
        }
    }

    private sealed record CatalogFile(int SchemaVersion, List<ManagedDeployment> Entries);
}
