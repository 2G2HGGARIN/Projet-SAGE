using Microsoft.Data.SqlClient;

namespace Sage100.Integration.Data.Deployment;

/// <summary>Mode d'hébergement de la base applicative, choisi au 1er lancement.</summary>
public enum DeploymentMode
{
    /// <summary>Base SQL locale au poste (LocalDB / SQL Express) — un journal par utilisateur.</summary>
    Local = 0,

    /// <summary>Base partagée sur une instance SQL désignée — audit consolidé.</summary>
    Centralized = 1
}

/// <summary>
/// Configuration de déploiement persistée localement sur le poste (pointe vers la base
/// applicative). C'est le seul réglage stocké en local ; tout le reste vit dans la base.
/// </summary>
public sealed class DeploymentConfig
{
    /// <summary>Nom de la base applicative.</summary>
    public const string DefaultDatabaseName = "Sage100Integration";

    /// <summary>Instance LocalDB par défaut pour le mode Local.</summary>
    public const string LocalDbInstance = @"(localdb)\MSSQLLocalDB";

    public DeploymentMode Mode { get; set; } = DeploymentMode.Local;

    /// <summary>Serveur\instance SQL (mode Centralisé). Ignoré en mode Local.</summary>
    public string? Server { get; set; }

    /// <summary>Nom de la base applicative.</summary>
    public string Database { get; set; } = DefaultDatabaseName;

    /// <summary>Authentification Windows intégrée (sinon login SQL).</summary>
    public bool IntegratedSecurity { get; set; } = true;

    /// <summary>Login SQL (si <see cref="IntegratedSecurity"/> = false).</summary>
    public string? SqlUser { get; set; }

    /// <summary>Mot de passe SQL (si login SQL). Non chiffré ici : à protéger (DPAPI) ultérieurement.</summary>
    public string? SqlPassword { get; set; }

    /// <summary>Construit la chaîne de connexion EF Core/SqlClient correspondant à ce mode.</summary>
    public string BuildConnectionString()
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = Mode == DeploymentMode.Local ? LocalDbInstance : (Server ?? LocalDbInstance),
            InitialCatalog = string.IsNullOrWhiteSpace(Database) ? DefaultDatabaseName : Database,
            TrustServerCertificate = true,
            IntegratedSecurity = IntegratedSecurity
        };
        if (!IntegratedSecurity)
        {
            builder.UserID = SqlUser ?? string.Empty;
            builder.Password = SqlPassword ?? string.Empty;
        }
        return builder.ConnectionString;
    }
}
