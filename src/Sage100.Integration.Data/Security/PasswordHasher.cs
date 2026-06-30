using System;
using System.Security.Cryptography;

namespace Sage100.Integration.Data.Security;

/// <summary>
/// Hachage de mots de passe par <b>PBKDF2</b> (Rfc2898, SHA-256). Stocke un sel aléatoire
/// par utilisateur ; ne conserve jamais le mot de passe en clair. Comparaison en temps
/// constant pour éviter les attaques temporelles.
/// </summary>
public static class PasswordHasher
{
    private const int SaltSize = 16;       // 128 bits
    private const int HashSize = 32;       // 256 bits
    private const int Iterations = 100_000;
    private static readonly HashAlgorithmName Algo = HashAlgorithmName.SHA256;

    public static (byte[] Hash, byte[] Salt) Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algo, HashSize);
        return (hash, salt);
    }

    public static bool Verify(string password, byte[] hash, byte[] salt)
    {
        if (string.IsNullOrEmpty(password) || hash.Length == 0 || salt.Length == 0)
            return false;
        var computed = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algo, hash.Length);
        return CryptographicOperations.FixedTimeEquals(computed, hash);
    }
}
