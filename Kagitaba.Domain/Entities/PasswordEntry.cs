namespace Kagitaba.Domain.Entities;

// Repräsentiert einen einzelnen Passwort-Eintrag (Grid-Karte) im Tresor eines Benutzers.
public class PasswordEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }

    // Metadaten (für Suche und Karten-Übersicht unverschlüsselt)
    public string Title { get; set; } = string.Empty;
    public string UsernameOrEmail { get; set; } = string.Empty;
    public string? Category { get; set; }

    // Sensibles Passwort: Wird vor dem Speichern lokal mit AES-256-GCM verschlüsselt
    public string EncryptedPassword { get; set; } = string.Empty;
    public string PasswordNonceBase64 { get; set; } = string.Empty;
    public string PasswordTagBase64 { get; set; } = string.Empty;

    // Optionale Notizen (z. B. Recovery-Codes oder Sicherheitsfragen) – ebenfalls Ende-zu-Ende verschlüsselt
    public string? EncryptedNotes { get; set; }
    public string? NotesNonceBase64 { get; set; }
    public string? NotesTagBase64 { get; set; }

    // Zeitstempel für die Passwort-Rotation (immer in UTC für Zeitzonen-Unabhängigkeit)
    public int RotationIntervalDays { get; set; } = 30;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastChangedUtc { get; set; } = DateTime.UtcNow;

    // Verlauf der letzten Passwort-Änderungen dieses Eintrags.
    public ICollection<PasswordHistoryItem> History { get; set; } = new List<PasswordHistoryItem>();

    // --- Fachliche Berechnungen (werden nicht in der DB gespeichert, sondern live berechnet) ---

    // Anzahl der Tage seit der letzten Passwort-Änderung.
    public int DaysSinceLastChange => (int)(DateTime.UtcNow - LastChangedUtc).TotalDays;

    // Gibt true zurück, sobald das Rotations-Intervall (Standard: 30 Tage) erreicht oder überschritten ist.
    public bool IsOverdue => DaysSinceLastChange >= RotationIntervalDays;

    // Zeigt an, um wie viele Tage das Passwort bereits überfällig ist (0, wenn noch im grünen Bereich).
    public int OverdueByDays => Math.Max(0, DaysSinceLastChange - RotationIntervalDays);
}