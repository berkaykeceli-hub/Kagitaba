namespace Kagitaba.Domain.Entities;

public class UserProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;

    // Gehashtes Master-Passwort (PBKDF2) + individueller Salt
    public string MasterPasswordHash { get; set; } = string.Empty;
    public byte[] EncryptionSalt { get; set; } = Array.Empty<byte>();

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Navigation Property: Alle Passwort-Grids dieses Profils
    public ICollection<PasswordEntry> PasswordEntries { get; set; } = new List<PasswordEntry>();
}
