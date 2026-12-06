namespace Kagitaba.Domain.Interfaces;

public interface IEncryptionService
{
    byte[] GenerateSalt(int size = 16);
    string HashMasterPassword(string masterPassword, byte[] salt);
    bool VerifyMasterPassword(string masterPassword, byte[] salt, string storedHash);

    // Leitet aus dem Master-Passwort den geheimen AES-256 Schlüssel ab
    byte[] DeriveEncryptionKey(string masterPassword, byte[] salt);

    // Ver- und Entschlüsselt einzelne App-Passwörter
    (string CipherText, byte[] Iv) Encrypt(string plainText, byte[] key);
    string Decrypt(string cipherText, byte[] iv, byte[] key);
}