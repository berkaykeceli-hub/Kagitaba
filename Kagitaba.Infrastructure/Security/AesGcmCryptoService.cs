using System.Security.Cryptography;
using System.Text;
using Kagitaba.Domain.Interfaces;

namespace Kagitaba.Infrastructure.Security;

// Clientseitige Zero-Knowledge-Kryptografie (PBKDF2-SHA256 + AES-256-GCM)
public class AesGcmCryptoService : ICryptoService
{
    private const int KeySizeBytes = 32;   // 256 Bit (AES-256)
    private const int NonceSizeBytes = 12; // 96 Bit Standard für GCM
    private const int TagSizeBytes = 16;   // 128 Bit Integritäts-Tag

    public byte[] GenerateSalt(int size = 16)
    {
        return RandomNumberGenerator.GetBytes(size);
    }

    public byte[] DeriveKey(string masterPassword, byte[] salt, int iterations = 600_000)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(masterPassword);
        if (salt is null || salt.Length < 8)
            throw new ArgumentException("Der Salt muss mindestens 8 Bytes lang sein.", nameof(salt));

        // Leitet aus Master-Passwort + Salt den eigentlichen 256-Bit-AES-Schlüssel ab
        return Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(masterPassword),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            KeySizeBytes);
    }

    public string ComputeAuthVerifier(byte[] derivedKey)
    {
        if (derivedKey is null || derivedKey.Length != KeySizeBytes)
            throw new ArgumentException("Ungültiger Encryption-Key.", nameof(derivedKey));

        // Zweite Ableitung für den Server-Login (Server erfährt niemals den echten Key)
        var verifierBytes = Rfc2898DeriveBytes.Pbkdf2(
            derivedKey,
            Encoding.UTF8.GetBytes("Kagitaba-Auth-Verifier-v1"),
            100_000,
            HashAlgorithmName.SHA256,
            32);

        return Convert.ToBase64String(verifierBytes);
    }

    public EncryptedPayload Encrypt(string plainText, byte[] key)
    {
        ArgumentNullException.ThrowIfNull(plainText);
        if (key is null || key.Length != KeySizeBytes)
            throw new ArgumentException("Der AES-Schlüssel muss exakt 32 Bytes (256 Bit) lang sein.", nameof(key));

        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var nonce = RandomNumberGenerator.GetBytes(NonceSizeBytes); // Frische Nonce pro Verschlüsselung
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[TagSizeBytes];

        using var aesGcm = new AesGcm(key, TagSizeBytes);
        aesGcm.Encrypt(nonce, plainBytes, cipherBytes, tag);

        return new EncryptedPayload(
            Convert.ToBase64String(cipherBytes),
            Convert.ToBase64String(nonce),
            Convert.ToBase64String(tag));
    }

    public string Decrypt(EncryptedPayload payload, byte[] key)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (key is null || key.Length != KeySizeBytes)
            throw new ArgumentException("Der AES-Schlüssel muss exakt 32 Bytes (256 Bit) lang sein.", nameof(key));

        var cipherBytes = Convert.FromBase64String(payload.CipherTextBase64);
        var nonce = Convert.FromBase64String(payload.NonceBase64);
        var tag = Convert.FromBase64String(payload.TagBase64);
        var plainBytes = new byte[cipherBytes.Length];

        using var aesGcm = new AesGcm(key, TagSizeBytes);
        aesGcm.Decrypt(nonce, cipherBytes, tag, plainBytes); // Prüft automatisch Key & Integritäts-Tag

        return Encoding.UTF8.GetString(plainBytes);
    }
}