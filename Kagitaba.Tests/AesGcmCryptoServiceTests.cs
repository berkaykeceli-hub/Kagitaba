using System.Security.Cryptography;
using Kagitaba.Domain.Interfaces;
using Kagitaba.Infrastructure.Security;

namespace Kagitaba.Tests;

public class AesGcmCryptoServiceTests
{
    private readonly AesGcmCryptoService _crypto = new();

    [Fact]
    public async Task EncryptAndDecrypt_ValidMasterPassword_ReturnsOriginalPlainText()
    {
        // Arrange
        var salt = _crypto.GenerateSalt();
        var key = await _crypto.DeriveKeyAsync("MeinSuperSicheresMasterPasswort2026!", salt, iterations: 10_000);
        const string originalPassword = "GeheimesSteamPasswort#99";

        // Act
        var encrypted = await _crypto.EncryptAsync(originalPassword, key);
        var decrypted = await _crypto.DecryptAsync(encrypted, key);

        // Assert
        Assert.NotEqual(originalPassword, encrypted.CipherTextBase64);
        Assert.Equal(originalPassword, decrypted);
    }

    [Fact]
    public async Task Encrypt_SamePlainTextTwice_ProducesDifferentCipherTexts()
    {
        // Arrange (Prüft, ob jede Verschlüsselung eine frische Nonce nutzt)
        var salt = _crypto.GenerateSalt();
        var key = await _crypto.DeriveKeyAsync("Master123!", salt, iterations: 10_000);
        const string plainText = "IdentischesPasswort";

        // Act
        var payload1 = await _crypto.EncryptAsync(plainText, key);
        var payload2 = await _crypto.EncryptAsync(plainText, key);

        // Assert
        Assert.NotEqual(payload1.NonceBase64, payload2.NonceBase64);
        Assert.NotEqual(payload1.CipherTextBase64, payload2.CipherTextBase64);
    }

    [Fact]
    public async Task Decrypt_TamperedCipherText_ThrowsCryptographicException()
    {
        // Arrange (Prüft das GCM-Integritätssiegel gegen Datenbank-Manipulation)
        var salt = _crypto.GenerateSalt();
        var key = await _crypto.DeriveKeyAsync("Master123!", salt, iterations: 10_000);
        var encrypted = await _crypto.EncryptAsync("TopSecret", key);

        var cipherBytes = Convert.FromBase64String(encrypted.CipherTextBase64);
        cipherBytes[0] ^= 0xFF; // Manipuliert gezielt das erste Byte
        var tamperedPayload = encrypted with { CipherTextBase64 = Convert.ToBase64String(cipherBytes) };

        // Act & Assert
        await Assert.ThrowsAnyAsync<CryptographicException>(() => _crypto.DecryptAsync(tamperedPayload, key));
    }

    [Fact]
    public async Task ComputeAuthVerifier_IsDeterministicAndDiffersFromKey()
    {
        // Arrange
        var salt = _crypto.GenerateSalt();
        var key = await _crypto.DeriveKeyAsync("Master123!", salt, iterations: 10_000);

        // Act
        var verifier1 = _crypto.ComputeAuthVerifier(key);
        var verifier2 = _crypto.ComputeAuthVerifier(key);

        // Assert
        Assert.Equal(verifier1, verifier2);
        Assert.NotEqual(Convert.ToBase64String(key), verifier1);
    }
}