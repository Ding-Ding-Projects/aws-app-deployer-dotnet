using System.Collections.ObjectModel;

namespace AwsAppDeployer.Models;

public enum PersonalWordingCacheState
{
    Missing,
    Loaded,
    Rejected,
    StorageUnavailable
}

public sealed record PersonalWordingCacheResult(
    PersonalWordingCacheState State,
    ReadOnlyDictionary<string, string> Replacements,
    PersonalWordingFailureCode FailureCode)
{
    public static PersonalWordingCacheResult Missing() =>
        new(PersonalWordingCacheState.Missing, EmptyReplacements(), PersonalWordingFailureCode.None);

    public static PersonalWordingCacheResult Loaded(ReadOnlyDictionary<string, string> replacements) =>
        new(PersonalWordingCacheState.Loaded, replacements, PersonalWordingFailureCode.None);

    public static PersonalWordingCacheResult Rejected(PersonalWordingFailureCode failureCode) =>
        new(PersonalWordingCacheState.Rejected, EmptyReplacements(), failureCode);

    public static PersonalWordingCacheResult StorageUnavailable() =>
        new(PersonalWordingCacheState.StorageUnavailable, EmptyReplacements(), PersonalWordingFailureCode.StorageUnavailable);

    private static ReadOnlyDictionary<string, string> EmptyReplacements() =>
        new(new Dictionary<string, string>(StringComparer.Ordinal));
}
