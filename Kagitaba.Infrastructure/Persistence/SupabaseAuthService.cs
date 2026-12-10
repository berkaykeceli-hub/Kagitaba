using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Kagitaba.Domain.Entities;
using Kagitaba.Domain.Interfaces;

namespace Kagitaba.Infrastructure.Persistence;

// Verbindet Supabase Auth (für RLS-Sessions) mit lokalem Zero-Knowledge-Master-Key
public class SupabaseAuthService
{
    private readonly HttpClient _http;
    private readonly string _supabaseUrl;
    private readonly string _anonKey;
    private readonly ICryptoService _crypto;
    private readonly SupabaseVaultRepository _repository;

    public SupabaseAuthService(
        HttpClient http,
        string supabaseUrl,
        string anonKey,
        ICryptoService crypto,
        SupabaseVaultRepository repository)
    {
        _http = http;
        _supabaseUrl = supabaseUrl.TrimEnd('/');
        _anonKey = anonKey;
        _crypto = crypto;
        _repository = repository;
    }

    // Registriert User: Leitet Salt + MasterKey + AuthVerifier lokal ab und sendet niemals Klartext an Supabase
    public async Task<(UserProfile Profile, byte[] MasterKey)> RegisterAsync(
        string username, string email, string masterPassword, CancellationToken ct = default)
    {
        var salt = _crypto.GenerateSalt();
        var masterKey = await _crypto.DeriveKeyAsync(masterPassword, salt);
        var authVerifier = _crypto.ComputeAuthVerifier(masterKey);

        var authResponse = await SendAuthRequestAsync(
            $"{_supabaseUrl}/auth/v1/signup",
            new { email, password = authVerifier },
            ct);

        _repository.SetAccessToken(authResponse.AccessToken);

        var profile = new UserProfile
        {
            Id = authResponse.User.Id,
            Username = username.Trim(),
            EncryptionSalt = salt,
            AuthVerifier = authVerifier,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _repository.CreateProfileAsync(profile, ct);
        return (profile, masterKey);
    }

    // Entsperrt Tresor: Holt Salt, berechnet lokal MasterKey + AuthVerifier und startet RLS-Session
    public async Task<(UserProfile Profile, byte[] MasterKey)> UnlockAsync(
        string username, string email, string masterPassword, CancellationToken ct = default)
    {
        var profile = await _repository.GetProfileByUsernameAsync(username.Trim(), ct)
            ?? throw new UnauthorizedAccessException("Benutzerprofil nicht gefunden.");

        var masterKey = await _crypto.DeriveKeyAsync(masterPassword, profile.EncryptionSalt);
        var authVerifier = _crypto.ComputeAuthVerifier(masterKey);

        var authResponse = await SendAuthRequestAsync(
            $"{_supabaseUrl}/auth/v1/token?grant_type=password",
            new { email, password = authVerifier },
            ct);

        _repository.SetAccessToken(authResponse.AccessToken);
        return (profile, masterKey);
    }

    private async Task<AuthResponseDto> SendAuthRequestAsync(string url, object payload, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("apikey", _anonKey);
        request.Content = JsonContent.Create(payload);

        using var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Supabase ({(int)response.StatusCode}): {errorBody}");
        }

        return await response.Content.ReadFromJsonAsync<AuthResponseDto>(ct)
            ?? throw new InvalidOperationException("Ungültige Auth-Antwort von Supabase.");
    }

    private record AuthResponseDto(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("user")] AuthUserDto User);

    private record AuthUserDto(
        [property: JsonPropertyName("id")] Guid Id);
}