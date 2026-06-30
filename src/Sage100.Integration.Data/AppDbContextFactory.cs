using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Sage100.Integration.Data.Deployment;

namespace Sage100.Integration.Data;

/// <summary>
/// Fabrique de <see cref="AppDbContext"/> en runtime (à partir d'une chaîne de connexion)
/// et au design-time (pour <c>dotnet ef migrations</c>). Au design-time, une chaîne
/// fictive suffit : le scaffolding des migrations ne se connecte pas à la base.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public static AppDbContext Create(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new AppDbContext(options);
    }

    /// <summary>Crée un contexte à partir de la configuration de déploiement.</summary>
    public static AppDbContext Create(DeploymentConfig config)
        => Create(config.BuildConnectionString());

    // Utilisé par les outils EF (dotnet ef). Chaîne fictive : aucune connexion réelle.
    public AppDbContext CreateDbContext(string[] args)
        => Create($"Server={DeploymentConfig.LocalDbInstance};Database={DeploymentConfig.DefaultDatabaseName};Trusted_Connection=True;TrustServerCertificate=True");
}
