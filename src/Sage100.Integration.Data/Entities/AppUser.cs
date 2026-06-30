using System;

namespace Sage100.Integration.Data.Entities;

/// <summary>Compte utilisateur de l'outil (authentification applicative).</summary>
public sealed class AppUser
{
    public int Id { get; set; }

    /// <summary>Identifiant de connexion (unique, insensible à la casse).</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>Nom affiché.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Empreinte PBKDF2 du mot de passe (jamais le mot de passe en clair).</summary>
    public byte[] PasswordHash { get; set; } = Array.Empty<byte>();

    /// <summary>Sel aléatoire associé au hachage.</summary>
    public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();

    public AppRole Role { get; set; } = AppRole.User;

    /// <summary>Compte actif (peut se connecter).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Le mot de passe doit être changé à la prochaine connexion (comptes par défaut).</summary>
    public bool MustChangePassword { get; set; }

    public DateTime CreatedUtc { get; set; }
}
