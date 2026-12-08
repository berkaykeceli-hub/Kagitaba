namespace Kagitaba.Domain.Entities;

// Speichert ein abgelöstes Vorgänger-Passwort verschlüsselt in der Historie,
// damit man bei einer Passwort-Rotation im Notfall auf alte Stände zurückgreifen kann.
public class PasswordHistoryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PasswordEntryId { get; set; }

    // Auch alte Passwörter werden niemals im Klartext gespeichert (eigenes AES-256-GCM Trio)
    public string EncryptedPassword { get; set; } = string.Empty;
    public string NonceBase64 { get; set; } = string.Empty;
    public string TagBase64 { get; set; } = string.Empty;

    // Zeitpunkt (UTC), an dem dieses Passwort durch ein neues ersetzt wurde.
    public DateTime ReplacedAtUtc { get; set; } = DateTime.UtcNow;
}