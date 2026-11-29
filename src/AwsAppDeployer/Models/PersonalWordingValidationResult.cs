using System.Collections.ObjectModel;

namespace AwsAppDeployer.Models;

public enum PersonalWordingFailureCode
{
    None,
    PayloadTooLarge,
    InvalidUtf8,
    InvalidJsonOrDepth,
    UnsupportedSchemaVersion,
    UnexpectedField,
    DuplicateKey,
    MissingEntries,
    InvalidEntryMap,
    EmptyKey,
    KeyTooLong,
    UnsafeKey,
    ReplacementMustBeString,
    ReplacementTooLong,
    ReplacementContainsForbiddenControl,
    StorageUnavailable
}

public sealed record PersonalWordingValidationResult(
    bool IsValid,
    ReadOnlyDictionary<string, string> Replacements,
    PersonalWordingFailureCode FailureCode)
{
    public static PersonalWordingValidationResult Success(Dictionary<string, string> entries) =>
        new(true, new ReadOnlyDictionary<string, string>(entries), PersonalWordingFailureCode.None);

    public static PersonalWordingValidationResult Failure(PersonalWordingFailureCode code) =>
        new(false, new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(StringComparer.Ordinal)), code);
}
