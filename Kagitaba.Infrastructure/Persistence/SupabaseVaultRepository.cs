using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Kagitaba.Domain.Entities;
using Kagitaba.Domain.Interfaces;

namespace Kagitaba.Infrastructure.Persistence;

// Supabase PostgREST-Implementierung von IVaultRepository (arbeitet mit Row-Level-Security via Bearer-Token)
public class SupabaseVaultRepository : IVaultRepository
{
    private readonly HttpClient _http;
    private readonly string _supabaseUrl;
    private readonly string _anonKey;
    private string? _accessToken;

    public SupabaseVaultRepository(HttpClient http, string supabaseUrl, string anonKey)
    {
        _http = http;
        _supabaseUrl = supabaseUrl.TrimEnd('/');
        _anonKey = anonKey;
    }

    // Setzt das JWT-Token nach erfolgreichem Supabase-Login für alle RLS-geschützten Requests
    public void SetAccessToken(string? accessToken) => _accessToken = accessToken;

    // Ruft das Profil sicher über eine SECURITY DEFINER RPC-Funktion ab, ohne user_profiles öffentlich lesbar zu machen
    public async Task<UserProfile?> GetProfileByUsernameAsync(string username, CancellationToken ct = default)
    {
        var url = $"{_supabaseUrl}/rest/v1/rpc/get_profile_for_unlock";
        using var request = CreateRequest(HttpMethod.Post, url, new { p_username = username }, preferMinimal: false);
        using var response = await _http.SendAsync(request, ct);
        await EnsureSuccessOrThrowAsync(response, "GetProfileByUsername", ct);

        var rows = await response.Content.ReadFromJsonAsync<List<UserProfileRow>>(ct);
        var row = rows?.FirstOrDefault();
        if (row is null) return null;

        return new UserProfile
        {
            Id = row.Id,
            Username = row.Username,
            EncryptionSalt = ParseBytea(row.EncryptionSalt),
            AuthVerifier = row.AuthVerifier,
            CreatedAtUtc = row.CreatedAtUtc
        };
    }

    public async Task CreateProfileAsync(UserProfile profile, CancellationToken ct = default)
    {
        var url = $"{_supabaseUrl}/rest/v1/user_profiles";
        var payload = new UserProfileRow(
            profile.Id,
            profile.Username,
            "\\x" + Convert.ToHexString(profile.EncryptionSalt),
            profile.AuthVerifier,
            profile.CreatedAtUtc);

        using var request = CreateRequest(HttpMethod.Post, url, payload);
        using var response = await _http.SendAsync(request, ct);
        await EnsureSuccessOrThrowAsync(response, "CreateProfile", ct);
    }

    public async Task<List<PasswordEntry>> GetEntriesByUserIdAsync(Guid userProfileId, CancellationToken ct = default)
    {
        // Lädt Einträge inklusive verknüpfter Historie in einem einzigen Request
        var url = $"{_supabaseUrl}/rest/v1/password_entries?user_profile_id=eq.{userProfileId}&select=*,password_history(*)";
        using var request = CreateRequest(HttpMethod.Get, url);
        using var response = await _http.SendAsync(request, ct);
        await EnsureSuccessOrThrowAsync(response, "GetEntriesByUserId", ct);

        var rows = await response.Content.ReadFromJsonAsync<List<PasswordEntryRow>>(ct) ?? new();
        return rows.Select(MapToDomain).ToList();
    }

    public async Task<PasswordEntry?> GetEntryByIdAsync(Guid entryId, CancellationToken ct = default)
    {
        var url = $"{_supabaseUrl}/rest/v1/password_entries?id=eq.{entryId}&select=*,password_history(*)";
        using var request = CreateRequest(HttpMethod.Get, url);
        using var response = await _http.SendAsync(request, ct);
        await EnsureSuccessOrThrowAsync(response, "GetEntryById", ct);

        var rows = await response.Content.ReadFromJsonAsync<List<PasswordEntryRow>>(ct);
        var row = rows?.FirstOrDefault();
        return row is null ? null : MapToDomain(row);
    }

    public async Task AddEntryAsync(PasswordEntry entry, CancellationToken ct = default)
    {
        var url = $"{_supabaseUrl}/rest/v1/password_entries";
        using var request = CreateRequest(HttpMethod.Post, url, MapToWriteRow(entry));
        using var response = await _http.SendAsync(request, ct);
        await EnsureSuccessOrThrowAsync(response, "AddEntry", ct);

        if (entry.History.Count > 0)
            await SyncHistoryAsync(entry, ct);
    }

    public async Task UpdateEntryAsync(PasswordEntry entry, CancellationToken ct = default)
    {
        var url = $"{_supabaseUrl}/rest/v1/password_entries?id=eq.{entry.Id}";
        using var request = CreateRequest(HttpMethod.Patch, url, MapToWriteRow(entry));
        using var response = await _http.SendAsync(request, ct);
        await EnsureSuccessOrThrowAsync(response, "UpdateEntry", ct);

        await SyncHistoryAsync(entry, ct);
    }

    public async Task DeleteEntryAsync(Guid entryId, CancellationToken ct = default)
    {
        var url = $"{_supabaseUrl}/rest/v1/password_entries?id=eq.{entryId}";
        using var request = CreateRequest(HttpMethod.Delete, url);
        using var response = await _http.SendAsync(request, ct);
        await EnsureSuccessOrThrowAsync(response, "DeleteEntry", ct);
    }

    // Ersetzt die Historien-Einträge eines Passworts sauber mit dem aktuellen Stand (max. 5 Items)
    private async Task SyncHistoryAsync(PasswordEntry entry, CancellationToken ct)
    {
        var deleteUrl = $"{_supabaseUrl}/rest/v1/password_history?password_entry_id=eq.{entry.Id}";
        using var delReq = CreateRequest(HttpMethod.Delete, deleteUrl);
        using var delRes = await _http.SendAsync(delReq, ct);
        await EnsureSuccessOrThrowAsync(delRes, "DeleteHistory", ct);

        if (entry.History.Count == 0) return;

        var insertUrl = $"{_supabaseUrl}/rest/v1/password_history";
        var historyRows = entry.History.Select(h => new PasswordHistoryRow(
            h.Id, entry.Id, h.EncryptedPassword, h.NonceBase64, h.TagBase64, h.ReplacedAtUtc)).ToList();

        using var insReq = CreateRequest(HttpMethod.Post, insertUrl, historyRows);
        using var insRes = await _http.SendAsync(insReq, ct);
        await EnsureSuccessOrThrowAsync(insRes, "InsertHistory", ct);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body = null, bool preferMinimal = true)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("apikey", _anonKey);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken ?? _anonKey);

        if (body is not null)
        {
            if (preferMinimal)
                request.Headers.Add("Prefer", "return=minimal");
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private static async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response, string operation, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync(ct);
        throw new InvalidOperationException($"Supabase DB-Fehler bei {operation} ({(int)response.StatusCode}): {body}");
    }

    private static byte[] ParseBytea(string value)
    {
        if (value.StartsWith("\\x", StringComparison.OrdinalIgnoreCase))
            return Convert.FromHexString(value[2..]);
        return Convert.FromBase64String(value);
    }

    private static PasswordEntry MapToDomain(PasswordEntryRow row) => new()
    {
        Id = row.Id,
        UserProfileId = row.UserProfileId,
        Title = row.Title,
        UsernameOrEmail = row.UsernameOrEmail,
        Category = row.Category,
        EncryptedPassword = row.EncryptedPassword,
        PasswordNonceBase64 = row.PasswordNonceBase64,
        PasswordTagBase64 = row.PasswordTagBase64,
        EncryptedNotes = row.EncryptedNotes,
        NotesNonceBase64 = row.NotesNonceBase64,
        NotesTagBase64 = row.NotesTagBase64,
        RotationIntervalDays = row.RotationIntervalDays,
        CreatedAtUtc = row.CreatedAtUtc,
        LastChangedUtc = row.LastChangedUtc,
        History = row.History?.Select(h => new PasswordHistoryItem
        {
            Id = h.Id,
            PasswordEntryId = h.PasswordEntryId,
            EncryptedPassword = h.EncryptedPassword,
            NonceBase64 = h.NonceBase64,
            TagBase64 = h.TagBase64,
            ReplacedAtUtc = h.ReplacedAtUtc
        }).ToList() ?? new List<PasswordHistoryItem>()
    };

    private static PasswordEntryWriteRow MapToWriteRow(PasswordEntry e) => new(
        e.Id,
        e.UserProfileId,
        e.Title,
        e.UsernameOrEmail,
        e.Category,
        e.EncryptedPassword,
        e.PasswordNonceBase64,
        e.PasswordTagBase64,
        e.EncryptedNotes,
        e.NotesNonceBase64,
        e.NotesTagBase64,
        e.RotationIntervalDays,
        e.CreatedAtUtc,
        e.LastChangedUtc);

    // Interne DTOs für snake_case <-> PascalCase Mapping mit PostgreSQL
    private record UserProfileRow(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("username")] string Username,
        [property: JsonPropertyName("encryption_salt")] string EncryptionSalt,
        [property: JsonPropertyName("auth_verifier")] string AuthVerifier,
        [property: JsonPropertyName("created_at_utc")] DateTime CreatedAtUtc);

    private record PasswordEntryRow(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("user_profile_id")] Guid UserProfileId,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("username_or_email")] string UsernameOrEmail,
        [property: JsonPropertyName("category")] string? Category,
        [property: JsonPropertyName("encrypted_password")] string EncryptedPassword,
        [property: JsonPropertyName("password_nonce_base64")] string PasswordNonceBase64,
        [property: JsonPropertyName("password_tag_base64")] string PasswordTagBase64,
        [property: JsonPropertyName("encrypted_notes")] string? EncryptedNotes,
        [property: JsonPropertyName("notes_nonce_base64")] string? NotesNonceBase64,
        [property: JsonPropertyName("notes_tag_base64")] string? NotesTagBase64,
        [property: JsonPropertyName("rotation_interval_days")] int RotationIntervalDays,
        [property: JsonPropertyName("created_at_utc")] DateTime CreatedAtUtc,
        [property: JsonPropertyName("last_changed_utc")] DateTime LastChangedUtc,
        [property: JsonPropertyName("password_history")] List<PasswordHistoryRow>? History);

    private record PasswordEntryWriteRow(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("user_profile_id")] Guid UserProfileId,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("username_or_email")] string UsernameOrEmail,
        [property: JsonPropertyName("category")] string? Category,
        [property: JsonPropertyName("encrypted_password")] string EncryptedPassword,
        [property: JsonPropertyName("password_nonce_base64")] string PasswordNonceBase64,
        [property: JsonPropertyName("password_tag_base64")] string PasswordTagBase64,
        [property: JsonPropertyName("encrypted_notes")] string? EncryptedNotes,
        [property: JsonPropertyName("notes_nonce_base64")] string? NotesNonceBase64,
        [property: JsonPropertyName("notes_tag_base64")] string? NotesTagBase64,
        [property: JsonPropertyName("rotation_interval_days")] int RotationIntervalDays,
        [property: JsonPropertyName("created_at_utc")] DateTime CreatedAtUtc,
        [property: JsonPropertyName("last_changed_utc")] DateTime LastChangedUtc);

    private record PasswordHistoryRow(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("password_entry_id")] Guid PasswordEntryId,
        [property: JsonPropertyName("encrypted_password")] string EncryptedPassword,
        [property: JsonPropertyName("nonce_base64")] string NonceBase64,
        [property: JsonPropertyName("tag_base64")] string TagBase64,
        [property: JsonPropertyName("replaced_at_utc")] DateTime ReplacedAtUtc);
}