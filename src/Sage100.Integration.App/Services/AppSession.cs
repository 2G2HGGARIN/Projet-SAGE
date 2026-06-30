using Sage100.Integration.Data.Deployment;
using Sage100.Integration.Data.Entities;
using Sage100.Integration.Data.Services;

namespace Sage100_Integration_App.Services;

/// <summary>
/// Session applicative : configuration de déploiement active, service d'identité, et
/// utilisateur connecté. Singleton simple (application mono-fenêtre). Sert de point d'accès
/// au contrôle des droits (rôle de l'utilisateur courant) pour les pages.
/// </summary>
public sealed class AppSession
{
    public static AppSession Instance { get; } = new();

    private AppSession() { }

    public LocalConfigStore ConfigStore { get; } = new();

    /// <summary>Configuration de déploiement chargée/définie (null tant que non configuré).</summary>
    public DeploymentConfig? Config { get; set; }

    /// <summary>Service d'identité bâti sur la configuration active.</summary>
    public IdentityService? Identity { get; private set; }

    /// <summary>Registre des bases Sage bâti sur la configuration active.</summary>
    public BaseRegistryService? Registry { get; private set; }

    /// <summary>Compte connecté (null avant authentification).</summary>
    public AppUser? CurrentUser { get; set; }

    public bool IsSuperAdmin => CurrentUser?.Role == AppRole.SuperAdmin;
    public bool IsAdmin => CurrentUser?.Role is AppRole.Admin or AppRole.SuperAdmin;

    /// <summary>Initialise le service d'identité à partir d'une configuration.</summary>
    public void UseConfig(DeploymentConfig config)
    {
        Config = config;
        Identity = new IdentityService(config);
        Registry = new BaseRegistryService(config);
    }
}
