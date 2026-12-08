namespace Kagitaba.Domain.Interfaces;

// Kapselt das Ergebnis einer AES-256-GCM-Verschlüsselung.
// Alle drei Bestandteile werden benötigt, um die Daten später wieder zu entschlüsseln und auf Manipulation zu prüfen.
// <param name="CipherTextBase64">Die eigentlichen verschlüsselten Daten als Base64-Text.</param>
// <param name="NonceBase64">Einmaliger Zufallswert (IV), damit gleiche Passwörter unterschiedlich verschlüsselt werden.</param>
// <param name="TagBase64">Kryptografisches Integritätssiegel – erkennt, ob jemand die Daten in der DB manipuliert hat.</param>
public record EncryptedPayload(string CipherTextBase64, string NonceBase64, string TagBase64);

// Definiert alle Zero-Knowledge-Kryptografie-Operationen (werden 100 % lokal auf dem Client ausgeführt).
public interface ICryptoService
{
    // Erzeugt einen kryptografisch zufälligen Salt (Startwert) für ein neues Benutzerkonto.
    byte[] GenerateSalt(int size = 16);

    // Leitet aus dem Master-Passwort und dem Salt per PBKDF2-SHA256 den 256-Bit-Schlüssel ab.
    // 600.000 Iterationen (OWASP-Standard) verlangsamen Brute-Force-Angriffe massiv.
    byte[] DeriveKey(string masterPassword, byte[] salt, int iterations = 600_000);

    // Erzeugt aus dem abgeleiteten Schlüssel einen separaten Login-Prüfwert für den Server (Supabase).
    // Dadurch erfährt der Server weder das Master-Passwort noch den echten Entschlüsselungs-Key.
    string ComputeAuthVerifier(byte[] derivedKey);

    // Verschlüsselt einen Klartext (z. B. Passwort oder Notiz) lokal mit AES-256-GCM.
    EncryptedPayload Encrypt(string plainText, byte[] key);

    // Entschlüsselt ein EncryptedPayload im Arbeitsspeicher zurück in Klartext.
    string Decrypt(EncryptedPayload payload, byte[] key);
}