namespace AwsAppDeployer.Models;

public enum ApplicationLanguageMode
{
    English,
    Cantonese,
    Bilingual
}

public sealed record LanguageModeLoadResult(
    ApplicationLanguageMode Mode,
    bool HasStoredValue,
    bool IsValid);
