namespace Sage100.Integration.Contracts;

/// <summary>
/// Paramètres de connexion à une base Sage 100c via les Objets Métiers.
/// Une base commerciale exige sa base comptable liée (voir <see cref="ComptableName"/>).
/// </summary>
public sealed class SageConnectionInfo
{
    /// <summary>
    /// Nom complet de la base comptable, au sens de la propriété <c>Name</c> des
    /// Objets Métiers (chemin du fichier <c>.gcm</c> ou identifiant base SQL selon
    /// le mode de déploiement).
    /// </summary>
    public string ComptableName { get; set; } = string.Empty;

    /// <summary>
    /// Nom de la base commerciale liée (propriété <c>Name</c>). Laisser vide pour
    /// un import purement comptable (écritures).
    /// </summary>
    public string? CommercialeName { get; set; }

    /// <summary>Serveur SQL hébergeant la base (propriété <c>CompanyServer</c>), optionnel.</summary>
    public string? CompanyServer { get; set; }

    /// <summary>Nom de la base SQL (propriété <c>CompanyDatabaseName</c>), optionnel.</summary>
    public string? CompanyDatabaseName { get; set; }

    /// <summary>Utilisateur Sage (Loggable.UserName).</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>Mot de passe Sage (Loggable.UserPwd).</summary>
    public string UserPassword { get; set; } = string.Empty;
}
