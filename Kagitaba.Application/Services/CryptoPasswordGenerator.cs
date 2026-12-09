using System.Security.Cryptography;
using Kagitaba.Domain.Interfaces;

namespace Kagitaba.Application.Services;

// Kryptografisch sicherer Passwort-Generator auf Basis von RandomNumberGenerator
public class CryptoPasswordGenerator : IPasswordGenerator
{
    private const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    private const string Digits = "0123456789";
    private const string SpecialChars = "!@#$%^&*()-_=+[]{}|;:,.<>?";
    private const string AmbiguousChars = "0O1lI";

    public string Generate(PasswordGenerationOptions options)
    {
        if (options.Length < 8)
            throw new ArgumentException("Das Passwort muss mindestens 8 Zeichen lang sein.", nameof(options));

        var pools = new List<string>();

        if (options.IncludeUppercase) pools.Add(FilterAmbiguous(Uppercase, options.ExcludeAmbiguousChars));
        if (options.IncludeLowercase) pools.Add(FilterAmbiguous(Lowercase, options.ExcludeAmbiguousChars));
        if (options.IncludeDigits) pools.Add(FilterAmbiguous(Digits, options.ExcludeAmbiguousChars));
        if (options.IncludeSpecialChars) pools.Add(FilterAmbiguous(SpecialChars, options.ExcludeAmbiguousChars));

        if (pools.Count == 0)
            throw new ArgumentException("Mindestens ein Zeichensatz muss ausgewählt sein.", nameof(options));

        var combinedPool = string.Concat(pools);
        var passwordChars = new char[options.Length];

        // Garantiert mindestens ein Zeichen aus jedem aktivierten Zeichensatz
        for (int i = 0; i < pools.Count; i++)
        {
            passwordChars[i] = GetRandomChar(pools[i]);
        }

        // Restliche Stellen zufällig aus dem Gesamt-Pool auffüllen
        for (int i = pools.Count; i < options.Length; i++)
        {
            passwordChars[i] = GetRandomChar(combinedPool);
        }

        // Reihenfolge kryptografisch durchmischen (Fisher-Yates-Shuffle), damit die garantierten Zeichen nicht immer vorne stehen
        RandomNumberGenerator.Shuffle(passwordChars.AsSpan());

        return new string(passwordChars);
    }

    private static string FilterAmbiguous(string source, bool exclude)
    {
        if (!exclude) return source;
        return new string(source.Where(c => !AmbiguousChars.Contains(c)).ToArray());
    }

    private static char GetRandomChar(string pool)
    {
        int index = RandomNumberGenerator.GetInt32(pool.Length);
        return pool[index];
    }
}