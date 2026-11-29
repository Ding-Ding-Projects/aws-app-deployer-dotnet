using System.IO;
using System.Text;
using System.Text.Json;
using AwsAppDeployer.Models;

namespace AwsAppDeployer.Services;

public sealed class LanguageModeStore
{
    private const int SchemaVersion = 1;
    private const int MaximumBytes = 4096;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AwsAppDeployer",
        "language-mode.json");

    public async Task<LanguageModeLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path)) return new LanguageModeLoadResult(ApplicationLanguageMode.English, false, true);

        try
        {
            var bytes = await LocalDataFile.ReadBoundedAsync(_path, MaximumBytes, cancellationToken);
            return new LanguageModeLoadResult(Parse(bytes), true, true);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or DecoderFallbackException)
        {
            return new LanguageModeLoadResult(ApplicationLanguageMode.English, true, false);
        }
    }

    public async Task SaveAsync(ApplicationLanguageMode mode, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        var payload = JsonSerializer.SerializeToUtf8Bytes(new LanguageModeRecord(SchemaVersion, mode.ToString()), JsonOptions);
        await LocalDataFile.WriteAtomicallyAsync(_path, payload, cancellationToken);
    }

    private static ApplicationLanguageMode Parse(ReadOnlySpan<byte> payload)
    {
        var json = StrictUtf8.GetString(payload);
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 2 });
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("The language preference is not an object.");

        var names = new HashSet<string>(StringComparer.Ordinal);
        JsonElement version = default;
        JsonElement modeValue = default;
        foreach (var property in root.EnumerateObject())
        {
            if (!names.Add(property.Name)) throw new InvalidDataException("The language preference contains duplicate fields.");
            switch (property.Name)
            {
                case "schemaVersion": version = property.Value; break;
                case "mode": modeValue = property.Value; break;
                default: throw new InvalidDataException("The language preference contains an unsupported field.");
            }
        }

        if (names.Count != 2 || version.ValueKind != JsonValueKind.Number ||
            !version.TryGetInt32(out var versionNumber) || versionNumber != SchemaVersion ||
            modeValue.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("The language preference schema is unsupported.");

        var storedValue = modeValue.GetString();
        if (!Enum.TryParse<ApplicationLanguageMode>(storedValue, ignoreCase: false, out var mode) || !Enum.IsDefined(mode))
            throw new InvalidDataException("The stored language mode is unsupported.");
        return mode;
    }

    private sealed record LanguageModeRecord(int SchemaVersion, string Mode);
}
