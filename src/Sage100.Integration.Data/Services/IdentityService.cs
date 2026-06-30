using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sage100.Integration.Data.Deployment;
using Sage100.Integration.Data.Entities;
using Sage100.Integration.Data.Security;

namespace Sage100.Integration.Data.Services;

/// <summary>
/// Opérations d'identité et d'amorçage de la base applicative : création/migration de la
/// base, semis des comptes par défaut (SUPERADMIN + Admin), authentification, changement de
/// mot de passe, et journalisation. Toutes les opérations passent par EF Core.
/// </summary>
public sealed class IdentityService
{
    /// <summary>Mot de passe par défaut du compte Admin amorcé (changement forcé à la 1re connexion).</summary>
    public const string DefaultAdminPassword = "Admin";

    private readonly DeploymentConfig _config;

    public IdentityService(DeploymentConfig config) => _config = config;

    private AppDbContext CreateContext() => AppDbContextFactory.Create(_config);

    /// <summary>
    /// Crée la base et applique les migrations, puis amorce les comptes par défaut si la base
    /// est vide. <paramref name="superAdminPassword"/> est le mot de passe du SUPERADMIN.
    /// Idempotent : ne ré-amorce pas si des comptes existent déjà.
    /// </summary>
    public async Task InitializeAsync(string superAdminUserName, string superAdminPassword,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync(cancellationToken);

        if (await db.Users.AnyAsync(cancellationToken))
            return;

        var (saHash, saSalt) = PasswordHasher.Hash(superAdminPassword);
        db.Users.Add(new AppUser
        {
            UserName = superAdminUserName,
            DisplayName = "Super administrateur",
            Role = AppRole.SuperAdmin,
            PasswordHash = saHash,
            PasswordSalt = saSalt,
            IsActive = true,
            MustChangePassword = false,
            CreatedUtc = DateTime.UtcNow
        });

        var (adHash, adSalt) = PasswordHasher.Hash(DefaultAdminPassword);
        db.Users.Add(new AppUser
        {
            UserName = "Admin",
            DisplayName = "Administrateur",
            Role = AppRole.Admin,
            PasswordHash = adHash,
            PasswordSalt = adSalt,
            IsActive = true,
            MustChangePassword = true,
            CreatedUtc = DateTime.UtcNow
        });

        db.Journal.Add(new JournalEntry
        {
            TimestampUtc = DateTime.UtcNow,
            UserName = superAdminUserName,
            Category = "Système",
            Action = "Initialisation",
            Details = $"Base applicative initialisée (mode {_config.Mode})."
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Applique les migrations en attente sur la base applicative. À appeler à chaque
    /// démarrage (après connexion) pour que le schéma suive les évolutions de l'outil,
    /// sans réinstallation. Idempotent si la base est déjà à jour.
    /// </summary>
    public async Task EnsureDatabaseAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>Authentifie un compte actif. Journalise le résultat. Renvoie le compte ou null.</summary>
    public async Task<AppUser?> AuthenticateAsync(string userName, string password,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var user = await db.Users.FirstOrDefaultAsync(
            u => u.UserName == userName && u.IsActive, cancellationToken);

        bool ok = user is not null && PasswordHasher.Verify(password, user.PasswordHash, user.PasswordSalt);

        db.Journal.Add(new JournalEntry
        {
            TimestampUtc = DateTime.UtcNow,
            UserName = userName,
            Category = "Auth",
            Action = "Connexion",
            Details = ok ? "Succès." : "Échec (identifiants invalides ou compte inactif)."
        });
        await db.SaveChangesAsync(cancellationToken);

        return ok ? user : null;
    }

    /// <summary>Change le mot de passe d'un compte et lève l'indicateur de changement forcé.</summary>
    public async Task ChangePasswordAsync(int userId, string newPassword,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var user = await db.Users.FindAsync([userId], cancellationToken)
            ?? throw new InvalidOperationException("Compte introuvable.");
        var (hash, salt) = PasswordHasher.Hash(newPassword);
        user.PasswordHash = hash;
        user.PasswordSalt = salt;
        user.MustChangePassword = false;
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Liste les comptes (pour l'écran Utilisateurs).</summary>
    public async Task<System.Collections.Generic.List<AppUser>> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        return await db.Users.AsNoTracking().OrderBy(u => u.UserName).ToListAsync(cancellationToken);
    }

    /// <summary>Renvoie les dernières entrées du journal (général, ou filtré sur une base).</summary>
    public async Task<System.Collections.Generic.List<JournalEntry>> GetRecentJournalAsync(
        int take = 200, string? sageBaseRef = null, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var query = db.Journal.AsNoTracking().AsQueryable();
        if (sageBaseRef is not null)
            query = query.Where(j => j.SageBaseRef == sageBaseRef);
        return await query.OrderByDescending(j => j.TimestampUtc).Take(take).ToListAsync(cancellationToken);
    }

    /// <summary>Ajoute une entrée au journal d'audit.</summary>
    public async Task LogAsync(string userName, string category, string action, string details,
        string? sageBaseRef = null, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        db.Journal.Add(new JournalEntry
        {
            TimestampUtc = DateTime.UtcNow,
            UserName = userName,
            Category = category,
            Action = action,
            Details = details,
            SageBaseRef = sageBaseRef
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
