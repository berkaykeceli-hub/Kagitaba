using Kagitaba.Domain.Entities;

namespace Kagitaba.Domain.Interfaces;

public interface IVaultRepository
{
    Task<UserProfile?> GetProfileByUsernameAsync(string username, CancellationToken ct = default);
    Task CreateProfileAsync(UserProfile profile, CancellationToken ct = default);

    Task<List<PasswordEntry>> GetEntriesByUserIdAsync(Guid userProfileId, CancellationToken ct = default);
    Task<PasswordEntry?> GetEntryByIdAsync(Guid entryId, CancellationToken ct = default);
    Task AddEntryAsync(PasswordEntry entry, CancellationToken ct = default);
    Task UpdateEntryAsync(PasswordEntry entry, CancellationToken ct = default);
    Task DeleteEntryAsync(Guid entryId, CancellationToken ct = default);
}