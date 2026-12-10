using Kagitaba.Application.Services;
using Kagitaba.Domain.Entities;
using Kagitaba.Domain.Interfaces;
using Kagitaba.Infrastructure.Security;

namespace Kagitaba.Tests;

public class VaultServiceTests : IAsyncLifetime
{
    private readonly AesGcmCryptoService _crypto = new();
    private readonly InMemoryVaultRepository _repo = new();
    private readonly VaultService _vaultService;
    private byte[] _masterKey = [];
    private readonly Guid _userId = Guid.NewGuid();

    public VaultServiceTests()
    {
        _vaultService = new VaultService(_repo, _crypto);
    }

    public async Task InitializeAsync()
    {
        var salt = _crypto.GenerateSalt();
        _masterKey = await _crypto.DeriveKeyAsync("TestMasterPasswort2026!", salt, iterations: 10_000);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateAndGetDecryptedEntries_EncryptsInStorageAndDecryptsInMemory()
    {
        var created = await _vaultService.CreateEntryAsync(
            _userId, _masterKey, "GitHub", "berkay@example.com", "SuperGeheim#1", "Development", "Recovery: 1234");

        // Im Repository darf kein Klartext liegen
        Assert.NotEqual("SuperGeheim#1", created.EncryptedPassword);
        Assert.NotEqual("Recovery: 1234", created.EncryptedNotes);

        var entries = await _vaultService.GetDecryptedEntriesAsync(_userId, _masterKey);
        var entry = Assert.Single(entries);

        Assert.Equal("SuperGeheim#1", entry.PlainPassword);
        Assert.Equal("Recovery: 1234", entry.PlainNotes);
        Assert.False(entry.IsOverdue);
    }

    [Fact]
    public async Task RotatePassword_MovesOldPasswordsToHistoryAndCapsAt5()
    {
        var entry = await _vaultService.CreateEntryAsync(
            _userId, _masterKey, "Discord", "berkay", "Passwort_V0");

        // 6 Mal rotieren -> Historie darf maximal 5 alte Passwörter behalten (V1 bis V5)
        for (int i = 1; i <= 6; i++)
        {
            await _vaultService.RotateOrUpdateEntryAsync(
                entry.Id, _masterKey, "Discord", "berkay", $"Passwort_V{i}");
        }

        var decrypted = (await _vaultService.GetDecryptedEntriesAsync(_userId, _masterKey)).Single();

        Assert.Equal("Passwort_V6", decrypted.PlainPassword);
        Assert.Equal(5, decrypted.History.Count);
        Assert.Contains(decrypted.History, h => h.PlainPassword == "Passwort_V5");
        Assert.DoesNotContain(decrypted.History, h => h.PlainPassword == "Passwort_V0");
    }

    [Fact]
    public async Task OverdueCalculation_DetectsExpired30DayRotation()
    {
        var entry = await _vaultService.CreateEntryAsync(
            _userId, _masterKey, "Bank", "berkay", "AltesPasswort#99", rotationIntervalDays: 30);

        // Simuliert, dass das Passwort vor 37 Tagen zuletzt geändert wurde
        entry.LastChangedUtc = DateTime.UtcNow.AddDays(-37);
        await _repo.UpdateEntryAsync(entry);

        var decrypted = (await _vaultService.GetDecryptedEntriesAsync(_userId, _masterKey)).Single();

        Assert.True(decrypted.IsOverdue);
        Assert.Equal(37, decrypted.DaysSinceLastChange);
        Assert.Equal(7, decrypted.OverdueByDays);
    }

    [Fact]
    public async Task ExportAndImportBackup_RestoresEncryptedEntriesProperly()
    {
        await _vaultService.CreateEntryAsync(_userId, _masterKey, "Steam", "gamer", "SteamPass!2026");

        var jsonBackup = await _vaultService.ExportEncryptedBackupJsonAsync(_userId);
        var secondUserId = Guid.NewGuid();
        var importedCount = await _vaultService.ImportEncryptedBackupJsonAsync(secondUserId, jsonBackup);

        Assert.Equal(1, importedCount);
        var importedEntries = await _vaultService.GetDecryptedEntriesAsync(secondUserId, _masterKey);
        Assert.Equal("SteamPass!2026", importedEntries.Single().PlainPassword);
    }

    // Leichtgewichtiges In-Memory-Repository für isolierte Unit-Tests
    private class InMemoryVaultRepository : IVaultRepository
    {
        private readonly List<PasswordEntry> _entries = new();

        public Task<UserProfile?> GetProfileByUsernameAsync(string username, CancellationToken ct = default)
            => Task.FromResult<UserProfile?>(null);

        public Task CreateProfileAsync(UserProfile profile, CancellationToken ct = default)
            => Task.CompletedTask;

        public Task<List<PasswordEntry>> GetEntriesByUserIdAsync(Guid userProfileId, CancellationToken ct = default)
            => Task.FromResult(_entries.Where(e => e.UserProfileId == userProfileId).ToList());

        public Task<PasswordEntry?> GetEntryByIdAsync(Guid entryId, CancellationToken ct = default)
            => Task.FromResult(_entries.FirstOrDefault(e => e.Id == entryId));

        public Task AddEntryAsync(PasswordEntry entry, CancellationToken ct = default)
        {
            _entries.Add(entry);
            return Task.CompletedTask;
        }

        public Task UpdateEntryAsync(PasswordEntry entry, CancellationToken ct = default)
            => Task.CompletedTask;

        public Task DeleteEntryAsync(Guid entryId, CancellationToken ct = default)
        {
            _entries.RemoveAll(e => e.Id == entryId);
            return Task.CompletedTask;
        }
    }
}