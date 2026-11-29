using System.IO;
using System.Security.Cryptography;
using System.Text;
using Amazon.ECR.Model;

namespace AwsAppDeployer.Services;

public sealed class EcrPublisher(DockerCli docker)
{
    public async Task<string> PublishAsync(
        AwsSession session,
        string repositoryName,
        string tag,
        string? buildContext,
        string sourceImage,
        Action<string> output,
        CancellationToken cancellationToken)
    {
        ValidateRepositoryName(repositoryName);
        if (string.IsNullOrWhiteSpace(tag) || tag.Any(char.IsWhiteSpace) || tag.Contains('/'))
            throw new InvalidOperationException("Use one non-empty image tag without whitespace or a slash.");
        if (string.IsNullOrWhiteSpace(buildContext) && string.IsNullOrWhiteSpace(sourceImage))
            throw new InvalidOperationException("Choose a local build context or enter an existing image reference.");

        using var ecr = session.CreateEcrClient();
        var repository = await FindOrCreateRepositoryAsync(ecr, repositoryName.Trim(), cancellationToken);
        var auth = await ecr.GetAuthorizationTokenAsync(new GetAuthorizationTokenRequest(), cancellationToken);
        var authorizationData = auth.AuthorizationData.SingleOrDefault()
            ?? throw new InvalidOperationException("ECR did not return an authorization endpoint for this account and region.");

        var encoded = Convert.FromBase64String(authorizationData.AuthorizationToken);
        string username;
        string password;
        try
        {
            var separator = Array.IndexOf(encoded, (byte)':');
            if (separator <= 0 || separator == encoded.Length - 1)
                throw new InvalidOperationException("ECR returned an invalid Docker authorization token.");
            username = Encoding.UTF8.GetString(encoded, 0, separator);
            password = Encoding.UTF8.GetString(encoded, separator + 1, encoded.Length - separator - 1);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encoded);
        }

        var endpoint = new Uri(authorizationData.ProxyEndpoint).Host;
        var targetImage = $"{repository.RepositoryUri}:{tag.Trim()}";
        try
        {
            output($"Signing in to {endpoint} with a short-lived ECR credential.");
            await docker.RunAsync(["login", "--username", username, "--password-stdin", endpoint], password, output, cancellationToken);
        }
        finally
        {
            password = string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(buildContext))
        {
            var fullPath = Path.GetFullPath(buildContext.Trim());
            if (!Directory.Exists(fullPath) || !File.Exists(Path.Combine(fullPath, "Dockerfile")))
                throw new InvalidOperationException("The selected build folder must contain a Dockerfile.");
            output($"Building the container image from {fullPath}.");
            await docker.RunAsync(["build", "--tag", targetImage, fullPath], null, output, cancellationToken);
        }
        else
        {
            ValidateImageReference(sourceImage);
            output($"Pulling {sourceImage.Trim()}.");
            await docker.RunAsync(["pull", sourceImage.Trim()], null, output, cancellationToken);
            await docker.RunAsync(["tag", sourceImage.Trim(), targetImage], null, output, cancellationToken);
        }

        output($"Pushing {targetImage}.");
        await docker.RunAsync(["push", targetImage], null, output, cancellationToken);
        return targetImage;
    }

    private static async Task<Repository> FindOrCreateRepositoryAsync(
        Amazon.ECR.IAmazonECR ecr,
        string name,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await ecr.CreateRepositoryAsync(new CreateRepositoryRequest
            {
                RepositoryName = name,
                ImageTagMutability = "IMMUTABLE",
                ImageScanningConfiguration = new ImageScanningConfiguration { ScanOnPush = true },
                EncryptionConfiguration = new EncryptionConfiguration { EncryptionType = "AES256" }
            }, cancellationToken);
            return created.Repository;
        }
        catch (RepositoryAlreadyExistsException)
        {
            var found = await ecr.DescribeRepositoriesAsync(new DescribeRepositoriesRequest
            {
                RepositoryNames = [name]
            }, cancellationToken);
            var repository = found.Repositories.SingleOrDefault()
                ?? throw new System.InvalidOperationException("ECR reported an existing repository but did not return it for inspection.");
            if (repository.ImageTagMutability != "IMMUTABLE")
                throw new System.InvalidOperationException("The existing ECR repository allows image tags to be overwritten. Use a new immutable repository before publishing.");
            if (repository.ImageScanningConfiguration?.ScanOnPush != true)
                throw new System.InvalidOperationException("The existing ECR repository does not scan images on push. Enable image scanning before publishing.");
            return repository;
        }
    }

    private static void ValidateRepositoryName(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 256 ||
            !System.Text.RegularExpressions.Regex.IsMatch(value, "^[a-z0-9]+(?:[._/-][a-z0-9]+)*$", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new InvalidOperationException("ECR repository names must use lowercase letters, numbers, periods, underscores, hyphens, or slashes, up to 256 characters.");
    }

    private static void ValidateImageReference(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Any(char.IsWhiteSpace) || value.Contains('\0'))
            throw new InvalidOperationException("Enter a valid image reference with no whitespace.");
    }
}
