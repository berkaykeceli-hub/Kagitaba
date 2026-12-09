using Kagitaba.Application.Services;
using Kagitaba.Domain.Interfaces;

namespace Kagitaba.Tests;

public class CryptoPasswordGeneratorTests
{
    private readonly CryptoPasswordGenerator _generator = new();

    [Fact]
    public void Generate_WithDefaultOptions_Returns16CharsAndExcludesAmbiguous()
    {
        var options = new PasswordGenerationOptions(Length: 16, ExcludeAmbiguousChars: true);

        var password = _generator.Generate(options);

        Assert.Equal(16, password.Length);
        Assert.DoesNotContain(password, c => "0O1lI".Contains(c));
    }

    [Fact]
    public void Generate_AllCharacterSetsEnabled_ContainsAtLeastOneOfEach()
    {
        var options = new PasswordGenerationOptions(
            Length: 12,
            IncludeUppercase: true,
            IncludeLowercase: true,
            IncludeDigits: true,
            IncludeSpecialChars: true,
            ExcludeAmbiguousChars: false);

        var password = _generator.Generate(options);

        Assert.Contains(password, char.IsUpper);
        Assert.Contains(password, char.IsLower);
        Assert.Contains(password, char.IsDigit);
        Assert.Contains(password, c => !char.IsLetterOrDigit(c));
    }

    [Fact]
    public void Generate_LengthBelow8_ThrowsArgumentException()
    {
        var options = new PasswordGenerationOptions(Length: 7);

        Assert.Throws<ArgumentException>(() => _generator.Generate(options));
    }
}