using System.Text.Json;
using Kagitaba.Application.DTOs;
using Kagitaba.Domain.Entities;
using Kagitaba.Domain.Interfaces;

namespace Kagitaba.Application.Services;

// Zentrale Geschäftslogik für Tresor-Operationen, Passwort-Rotation, Historie und Backups
public class VaultService
{
    private const int MaxHistoryItems = 5;
    private readonly IVaultRepository _repository;
    private readonly ICryptoService _crypto;

    public VaultService(IVaultRepository repository, ICryptoService crypto)
    {
        _repository = repository;
        _crypto = crypto;
    }

    // Lädt alle Einträge eines Users und entschlüsselt sie lokal im Arbeitsspeicher
    public async Task<List<DecryptedPasswordDto>> GetDecryptedEntriesAsync(
        Guid userProfileId, byte[] masterKey, CancellationToken ct = default)
    {
        var entries = await _repository.GetEntriesByUserIdAsync(userProfileId, ct);
        var result = new List<DecryptedPasswordDto>(entries.Count);

        foreach (var entry in entries)
        {
            result.Add(await DecryptEntryAsync(entry, masterKey));
        }

        return result;
    }

    // Erstellt einen neuen Eintrag und verschlüsselt Passwort + Notizen vor dem Speichern
    public async Task<PasswordEntry> CreateEntryAsync(
        Guid userProfileId,
        byte[] masterKey,
        string title,
        string usernameOrEmail,
        string plainPassword,
        string? category = null,
        string? plainNotes = null,
        int rotationIntervalDays = 30,
        CancellationToken ct = default)
    {
        var encryptedPw = await _crypto.EncryptAsync(plainPassword, masterKey);
        EncryptedPayload? encryptedNotes = string.IsNullOrWhiteSpace(plainNotes)
            ? null
            : await _crypto.EncryptAsync(plainNotes, masterKey);

        var now = DateTime.UtcNow;
        var entry = new PasswordEntry
        {
            UserProfileId = userProfileId,
            Title = title.Trim(),
            UsernameOrEmail = usernameOrEmail.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? null : category.Trim(),
            EncryptedPassword = encryptedPw.CipherTextBase64,
            PasswordNonceBase64 = encryptedPw.NonceBase64,
            PasswordTagBase64 = encryptedPw.TagBase64,
            EncryptedNotes = encryptedNotes?.CipherTextBase64,
            NotesNonceBase64 = encryptedNotes?.NonceBase64,
            NotesTagBase64 = encryptedNotes?.TagBase64,
            RotationIntervalDays = rotationIntervalDays,
            CreatedAtUtc = now,
            LastChangedUtc = now
        };

        await _repository.AddEntryAsync(entry, ct);
        return entry;
    }

    // Aktualisiert einen Eintrag – bei Passwortänderung wird das alte Passwort verschlüsselt in die Historie geschoben
    public async Task RotateOrUpdateEntryAsync(
        Guid entryId,
        byte[] masterKey,
        string title,
        string usernameOrEmail,
        string newPlainPassword,
        string? category = null,
        string? plainNotes = null,
        int rotationIntervalDays = 30,
        CancellationToken ct = default)
    {
        var entry = await _repository.GetEntryByIdAsync(entryId, ct)
            ?? throw new KeyNotFoundException("Passwort-Eintrag wurde nicht gefunden.");

        var currentPlainPassword = await _crypto.DecryptAsync(
            new EncryptedPayload(entry.EncryptedPassword, entry.PasswordNonceBase64, entry.PasswordTagBase64),
            masterKey);

        // Nur wenn sich das Passwort wirklich geändert hat: Altes Passwort in die Historie sichern & Timer zurücksetzen
        if (currentPlainPassword != newPlainPassword)
        {
            entry.History.Add(new PasswordHistoryItem
            {
                PasswordEntryId = entry.Id,
                EncryptedPassword = entry.EncryptedPassword,
                NonceBase64 = entry.PasswordNonceBase64,
                TagBase64 = entry.PasswordTagBase64,
                ReplacedAtUtc = DateTime.UtcNow
            });

            // Nur die letzten 5 Passwörter behalten
            while (entry.History.Count > MaxHistoryItems)
            {
                var oldest = entry.History.OrderBy(h => h.ReplacedAtUtc).First();
                entry.History.Remove(oldest);
            }

            var newEncryptedPw = await _crypto.EncryptAsync(newPlainPassword, masterKey);
            entry.EncryptedPassword = newEncryptedPw.CipherTextBase64;
            entry.PasswordNonceBase64 = newEncryptedPw.NonceBase64;
            entry.PasswordTagBase64 = newEncryptedPw.TagBase64;
            entry.LastChangedUtc = DateTime.UtcNow;
        }

        entry.Title = title.Trim();
        entry.UsernameOrEmail = usernameOrEmail.Trim();
        entry.Category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        entry.RotationIntervalDays = rotationIntervalDays;

        if (string.IsNullOrWhiteSpace(plainNotes))
        {
            entry.EncryptedNotes = null;
            entry.NotesNonceBase64 = null;
            entry.NotesTagBase64 = null;
        }
        else
        {
            var encryptedNotes = await _crypto.EncryptAsync(plainNotes, masterKey);
            entry.EncryptedNotes = encryptedNotes.CipherTextBase64;
            entry.NotesNonceBase64 = encryptedNotes.NonceBase64;
            entry.NotesTagBase64 = encryptedNotes.TagBase64;
        }

        await _repository.UpdateEntryAsync(entry, ct);
    }

    public Task DeleteEntryAsync(Guid entryId, CancellationToken ct = default)
        => _repository.DeleteEntryAsync(entryId, ct);

    // Exportiert alle verschlüsselten Einträge als JSON (Zero-Knowledge bleibt auch im Backup gewahrt)
    public async Task<string> ExportEncryptedBackupJsonAsync(Guid userProfileId, CancellationToken ct = default)
    {
        var entries = await _repository.GetEntriesByUserIdAsync(userProfileId, ct);
        return JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true });
    }

    // Importiert Einträge aus einem verschlüsselten JSON-Backup in das Profil des Users
    public async Task<int> ImportEncryptedBackupJsonAsync(
        Guid userProfileId, string jsonBackup, CancellationToken ct = default)
    {
        var importedEntries = JsonSerializer.Deserialize<List<PasswordEntry>>(jsonBackup);
        if (importedEntries is null || importedEntries.Count == 0)
            return 0;

        foreach (var entry in importedEntries)
        {
            entry.Id = Guid.NewGuid();
            entry.UserProfileId = userProfileId;
            entry.UserProfile = null;

            foreach (var historyItem in entry.History)
            {
                historyItem.Id = Guid.NewGuid();
                historyItem.PasswordEntryId = entry.Id;
            }

            await _repository.AddEntryAsync(entry, ct);
        }

        return importedEntries.Count;
    }

    private async Task<DecryptedPasswordDto> DecryptEntryAsync(PasswordEntry entry, byte[] masterKey)
    {
        var plainPassword = await _crypto.DecryptAsync(
            new EncryptedPayload(entry.EncryptedPassword, entry.PasswordNonceBase64, entry.PasswordTagBase64),
            masterKey);

        string? plainNotes = null;
        if (!string.IsNullOrEmpty(entry.EncryptedNotes) &&
            !string.IsNullOrEmpty(entry.NotesNonceBase64) &&
            !string.IsNullOrEmpty(entry.NotesTagBase64))
        {
            plainNotes = await _crypto.DecryptAsync(
                new EncryptedPayload(entry.EncryptedNotes, entry.NotesNonceBase64, entry.NotesTagBase64),
                masterKey);
        }

        var historyDtos = new List<DecryptedHistoryDto>();
        foreach (var h in entry.History.OrderByDescending(h => h.ReplacedAtUtc))
        {
            var decryptedHistoryPw = await _crypto.DecryptAsync(
                new EncryptedPayload(h.EncryptedPassword, h.NonceBase64, h.TagBase64),
                masterKey);
            historyDtos.Add(new DecryptedHistoryDto(h.Id, decryptedHistoryPw, h.ReplacedAtUtc));
        }

        return new DecryptedPasswordDto(
            entry.Id,
            entry.Title,
            entry.UsernameOrEmail,
            entry.Category,
            plainPassword,
            plainNotes,
            entry.RotationIntervalDays,
            entry.CreatedAtUtc,
            entry.LastChangedUtc,
            entry.DaysSinceLastChange,
            entry.IsOverdue,
            entry.OverdueByDays,
            historyDtos);
    }
}