using System.Security.Cryptography;
using System.Text;
using Kagitaba.Domain.Interfaces;
using Microsoft.JSInterop;

namespace Kagitaba.Web.Services;

public class WebCryptoService : ICryptoService
{
    private readonly IJSRuntime _js;

    public WebCryptoService(IJSRuntime js)
    {
        _js = js;
    }

    public byte[] GenerateSalt(int size = 32)
        => RandomNumberGenerator.GetBytes(size);

    public async Task<byte[]> DeriveKeyAsync(string masterPassword, byte[] salt, int iterations = 600_000)
    {
        var saltBase64 = Convert.ToBase64String(salt);
        var keyBase64 = await _js.InvokeAsync<string>(
            "kagitabaCrypto.deriveKey", masterPassword, saltBase64, iterations);
        return Convert.FromBase64String(keyBase64);
    }

    public string ComputeAuthVerifier(byte[] masterKey)
    {
        using var hmac = new HMACSHA256(masterKey);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes("kagitaba-auth-verifier-v1"));
        return Convert.ToBase64String(hash);
    }

    public async Task<EncryptedPayload> EncryptAsync(string plainText, byte[] masterKey)
    {
        var keyBase64 = Convert.ToBase64String(masterKey);
        return await _js.InvokeAsync<EncryptedPayload>(
            "kagitabaCrypto.encrypt", plainText, keyBase64);
    }

    public async Task<string> DecryptAsync(EncryptedPayload payload, byte[] masterKey)
    {
        var keyBase64 = Convert.ToBase64String(masterKey);
        return await _js.InvokeAsync<string>(
            "kagitabaCrypto.decrypt",
            payload.CipherTextBase64,
            payload.NonceBase64,
            payload.TagBase64,
            keyBase64);
    }
}