using System.IO;
using AwsAppDeployer.Models;

namespace AwsAppDeployer.Services;

public sealed class PersonalWordingCacheService
{
    private readonly string _cachePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AwsAppDeployer",
        "personal-wording.cache.json");
    private readonly PersonalWordingJsonValidator _validator;

    public PersonalWordingCacheService(PersonalWordingJsonValidator? validator = null)
    {
        _validator = validator ?? new PersonalWordingJsonValidator();
    }

    public async Task<PersonalWordingCacheResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_cachePath)) return PersonalWordingCacheResult.Missing();

        byte[] payload;
        try
        {
            payload = await LocalDataFile.ReadBoundedAsync(
                _cachePath,
                PersonalWordingJsonValidator.MaximumPayloadBytes,
                cancellationToken);
        }
        catch (InvalidDataException)
        {
            return PersonalWordingCacheResult.Rejected(PersonalWordingFailureCode.PayloadTooLarge);
        }
        catch (FileNotFoundException)
        {
            return PersonalWordingCacheResult.Missing();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return PersonalWordingCacheResult.StorageUnavailable();
        }

        var validation = _validator.Validate(payload);
        return validation.IsValid
            ? PersonalWordingCacheResult.Loaded(validation.Replacements)
            : PersonalWordingCacheResult.Rejected(validation.FailureCode);
    }

    public async Task<PersonalWordingCacheResult> ImportAsync(
        ReadOnlyMemory<byte> candidate,
        CancellationToken cancellationToken = default)
    {
        var payload = candidate.ToArray();
        var validation = _validator.Validate(payload);
        if (!validation.IsValid)
            return PersonalWordingCacheResult.Rejected(validation.FailureCode);

        try
        {
            await LocalDataFile.WriteAtomicallyAsync(_cachePath, payload, cancellationToken);
            return PersonalWordingCacheResult.Loaded(validation.Replacements);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return PersonalWordingCacheResult.StorageUnavailable();
        }
    }

    public Task<bool> ClearAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var existed = File.Exists(_cachePath);
        if (existed) File.Delete(_cachePath);
        return Task.FromResult(existed);
    }
}
