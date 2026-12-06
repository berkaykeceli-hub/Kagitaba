namespace Kagitaba.Domain.Interfaces;

public interface IPasswordGenerator
{
    string Generate(
        int length = 16,
        bool includeUppercase = true,
        bool includeLowercase = true,
        bool includeNumbers = true,
        bool includeSpecialChars = true);
}