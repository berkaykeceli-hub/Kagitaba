namespace Kagitaba.Domain.Interfaces;

public record EncryptedPayload(string CipherTextBase64, string NonceBase64, string TagBase64);

public interface ICryptoService
{
    byte[] GenerateSalt(int size = 32);
    Task<byte[]> DeriveKeyAsync(string masterPassword, byte[] salt, int iterations = 600_000);
    string ComputeAuthVerifier(byte[] masterKey);
    Task<EncryptedPayload> EncryptAsync(string plainText, byte[] masterKey);
    Task<string> DecryptAsync(EncryptedPayload payload, byte[] masterKey);
}