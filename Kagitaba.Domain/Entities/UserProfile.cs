namespace Kagitaba.Domain.Entities;

// Repräsentiert ein Benutzerprofil mit eigenem Salt und Auth-Verifier für Zero-Knowledge-Login.
public class UserProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;

    // Individueller Zufalls-Salt zur Ableitung des Master-Keys (PBKDF2).
    public byte[] EncryptionSalt { get; set; } = Array.Empty<byte>();

    // Abgeleiteter Prüf-Hash zur Anmeldung (lässt keinen Rückschluss auf den Encryption-Key zu).
    public string AuthVerifier { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Alle gespeicherten Passwort-Einträge dieses Profils.
    public ICollection<PasswordEntry> PasswordEntries { get; set; } = new List<PasswordEntry>();
}