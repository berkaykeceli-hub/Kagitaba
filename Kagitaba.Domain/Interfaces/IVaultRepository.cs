using Kagitaba.Domain.Entities;

namespace Kagitaba.Domain.Interfaces;

public interface IVaultRepository
{
    Task<UserProfile?> GetUserByUsernameAsync(string username);
    Task<List<UserProfile>> GetAllUsersAsync();
    Task AddUserAsync(UserProfile user);

    Task<List<PasswordEntry>> GetEntriesForUserAsync(Guid userId);
    Task AddEntryAsync(PasswordEntry entry);
    Task UpdateEntryAsync(PasswordEntry entry);
    Task DeleteEntryAsync(Guid entryId);
}