using System.Security.Cryptography;
using System.Text;
using Kagitaba.Domain.Interfaces;

namespace Kagitaba.Infrastructure.Security;

public class AesGcmCryptoService : ICryptoService
{
    private const int KeySizeBytes = 32;   // 256 Bit
    private const int NonceSizeBytes = 12; // 96 Bit (Standard für AES-GCM)
    private const int TagSizeBytes = 16;   // 128 Bit Integritäts-Tag

    public byte[] GenerateSalt(int size = 32)
        => RandomNumberGenerator.GetBytes(size);

    public Task<byte[]> DeriveKeyAsync(string masterPassword, byte[] salt, int iterations = 600_000)
    {
        var key = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(masterPassword),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            KeySizeBytes);

        return Task.FromResult(key);
    }

    public string ComputeAuthVerifier(byte[] masterKey)
    {
        using var hmac = new HMACSHA256(masterKey);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes("kagitaba-auth-verifier-v1"));
        return Convert.ToBase64String(hash);
    }

    public Task<EncryptedPayload> EncryptAsync(string plainText, byte[] masterKey)
    {
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var nonce = RandomNumberGenerator.GetBytes(NonceSizeBytes);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[TagSizeBytes];

        using var aesGcm = new AesGcm(masterKey, TagSizeBytes);
        aesGcm.Encrypt(nonce, plainBytes, cipherBytes, tag);

        var payload = new EncryptedPayload(
            Convert.ToBase64String(cipherBytes),
            Convert.ToBase64String(nonce),
            Convert.ToBase64String(tag));

        return Task.FromResult(payload);
    }

    public Task<string> DecryptAsync(EncryptedPayload payload, byte[] masterKey)
    {
        var cipherBytes = Convert.FromBase64String(payload.CipherTextBase64);
        var nonce = Convert.FromBase64String(payload.NonceBase64);
        var tag = Convert.FromBase64String(payload.TagBase64);
        var plainBytes = new byte[cipherBytes.Length];

        using var aesGcm = new AesGcm(masterKey, TagSizeBytes);
        aesGcm.Decrypt(nonce, cipherBytes, tag, plainBytes);

        return Task.FromResult(Encoding.UTF8.GetString(plainBytes));
    }
}