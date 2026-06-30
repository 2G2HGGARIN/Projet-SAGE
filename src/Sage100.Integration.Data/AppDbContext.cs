using Microsoft.EntityFrameworkCore;
using Sage100.Integration.Data.Entities;

namespace Sage100.Integration.Data;

/// <summary>
/// Contexte EF Core de la <b>base applicative</b> (distincte de Sage). Hébergée selon le
/// mode de déploiement choisi au 1er lancement : LocalDB/SQL Express (mode Local) ou une
/// instance SQL partagée (mode Centralisé). Même schéma et mêmes migrations dans les deux cas.
/// </summary>
public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<JournalEntry> Journal => Set<JournalEntry>();
    public DbSet<SageBase> SageBases => Set<SageBase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(e =>
        {
            e.ToTable("Users");
            e.HasKey(u => u.Id);
            e.Property(u => u.UserName).HasMaxLength(64).IsRequired();
            e.HasIndex(u => u.UserName).IsUnique();
            e.Property(u => u.DisplayName).HasMaxLength(128);
            e.Property(u => u.Role).HasConversion<int>();
        });

        modelBuilder.Entity<JournalEntry>(e =>
        {
            e.ToTable("Journal");
            e.HasKey(j => j.Id);
            e.Property(j => j.UserName).HasMaxLength(64);
            e.Property(j => j.Category).HasMaxLength(32);
            e.Property(j => j.Action).HasMaxLength(32);
            e.Property(j => j.SageBaseRef).HasMaxLength(256);
            e.HasIndex(j => j.TimestampUtc);
            e.HasIndex(j => j.SageBaseRef);
        });

        modelBuilder.Entity<SageBase>(e =>
        {
            e.ToTable("SageBases");
            e.HasKey(b => b.Id);
            e.Property(b => b.Label).HasMaxLength(128).IsRequired();
            e.Property(b => b.RaisonSociale).HasMaxLength(64);
            e.Property(b => b.ComptableName).HasMaxLength(512).IsRequired();
            e.Property(b => b.CommercialeName).HasMaxLength(512);
            e.Property(b => b.CompanyServer).HasMaxLength(256);
            e.Property(b => b.CompanyDatabaseName).HasMaxLength(256);
            e.Property(b => b.SageUser).HasMaxLength(64);
            e.Property(b => b.CreatedBy).HasMaxLength(64);
            // Unicité : on n'enregistre pas deux fois la même base comptable.
            e.HasIndex(b => b.ComptableName).IsUnique();
        });
    }
}
