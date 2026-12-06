namespace Kagitaba.Domain.Entities;

public class PasswordEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }

    // Name des Grids / der App (z. B. "Steam", "GitHub", "Online Banking")
    public string Title { get; set; } = string.Empty;
    public string UsernameOrEmail { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string? Notes { get; set; }

    // Das Passwort wird NIEMALS im Klartext in der DB gespeichert (AES-256)
    public string EncryptedPassword { get; set; } = string.Empty;
    public byte[] InitializationVector { get; set; } = Array.Empty<byte>();

    // Zeitstempel für die 30-Tage-Rotations-Erinnerung
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastPasswordChangeUtc { get; set; } = DateTime.UtcNow;

    // Fachliche Logik direkt in der Domain:
    public int DaysSinceLastChange => (int)(DateTime.UtcNow - LastPasswordChangeUtc).TotalDays;
    public bool NeedsRotation => DaysSinceLastChange >= 30;
}