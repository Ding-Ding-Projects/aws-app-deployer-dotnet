using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using AwsAppDeployer.Models;

namespace AwsAppDeployer.Services;

public sealed class PersonalWordingJsonValidator
{
    public const int MaximumPayloadBytes = 256 * 1024;
    public const int MaximumDepth = 8;
    public const int MaximumKeyCodePoints = 160;
    public const int MaximumReplacementCodePoints = 1000;
    private const int SupportedSchemaVersion = 1;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly HashSet<string> UnsafeKeys = new(StringComparer.Ordinal)
    {
        "__proto__",
        "prototype",
        "constructor"
    };

    public PersonalWordingValidationResult Validate(ReadOnlyMemory<byte> payload)
    {
        if (payload.Length > MaximumPayloadBytes)
            return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.PayloadTooLarge);

        string json;
        try
        {
            json = StrictUtf8.GetString(payload.Span);
        }
        catch (DecoderFallbackException)
        {
            return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.InvalidUtf8);
        }

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                MaxDepth = MaximumDepth,
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false
            });
            return ValidateDocument(document.RootElement);
        }
        catch (JsonException)
        {
            return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.InvalidJsonOrDepth);
        }
    }

    private static PersonalWordingValidationResult ValidateDocument(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.UnexpectedField);

        JsonElement versionElement = default;
        JsonElement entriesElement = default;
        var rootKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in root.EnumerateObject())
        {
            if (!rootKeys.Add(property.Name))
                return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.DuplicateKey);

            switch (property.Name)
            {
                case "schemaVersion":
                    versionElement = property.Value;
                    break;
                case "entries":
                    entriesElement = property.Value;
                    break;
                default:
                    return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.UnexpectedField);
            }
        }

        if (!rootKeys.Contains("schemaVersion") || versionElement.ValueKind != JsonValueKind.Number ||
            !versionElement.TryGetInt32(out var schemaVersion) || schemaVersion != SupportedSchemaVersion)
            return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.UnsupportedSchemaVersion);
        if (!rootKeys.Contains("entries"))
            return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.MissingEntries);
        if (entriesElement.ValueKind != JsonValueKind.Object)
            return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.InvalidEntryMap);

        var entryKeys = new HashSet<string>(StringComparer.Ordinal);
        var replacements = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in entriesElement.EnumerateObject())
        {
            if (!entryKeys.Add(entry.Name))
                return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.DuplicateKey);
            if (entry.Name.Length == 0)
                return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.EmptyKey);
            if (CountCodePoints(entry.Name) > MaximumKeyCodePoints)
                return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.KeyTooLong);
            if (UnsafeKeys.Contains(entry.Name))
                return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.UnsafeKey);
            if (entry.Value.ValueKind != JsonValueKind.String)
                return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.ReplacementMustBeString);

            var replacement = entry.Value.GetString() ?? string.Empty;
            if (CountCodePoints(replacement) > MaximumReplacementCodePoints)
                return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.ReplacementTooLong);
            if (HasForbiddenControlCharacter(replacement))
                return PersonalWordingValidationResult.Failure(PersonalWordingFailureCode.ReplacementContainsForbiddenControl);

            replacements.Add(entry.Name, replacement);
        }

        return PersonalWordingValidationResult.Success(replacements);
    }

    private static int CountCodePoints(string value) => value.EnumerateRunes().Count();

    private static bool HasForbiddenControlCharacter(string value)
    {
        foreach (var rune in value.EnumerateRunes())
        {
            var point = rune.Value;
            if (point <= 0x08 || point is 0x0B or 0x0C || point is >= 0x0E and <= 0x1F || point == 0x7F)
                return true;
        }

        return false;
    }
}
