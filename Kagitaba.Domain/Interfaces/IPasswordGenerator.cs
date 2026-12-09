namespace Kagitaba.Domain.Interfaces;

public record PasswordGenerationOptions(
    int Length = 16,
    bool IncludeUppercase = true,
    bool IncludeLowercase = true,
    bool IncludeDigits = true,
    bool IncludeSpecialChars = true,
    bool ExcludeAmbiguousChars = true);

public interface IPasswordGenerator
{
    string Generate(PasswordGenerationOptions options);
}