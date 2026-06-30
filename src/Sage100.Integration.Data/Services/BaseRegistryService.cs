using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sage100.Integration.Data.Deployment;
using Sage100.Integration.Data.Entities;

namespace Sage100.Integration.Data.Services;

/// <summary>Registre des bases Sage : liste, ajout (avec contrôle d'unicité), suppression, journal.</summary>
public sealed class BaseRegistryService
{
    private readonly DeploymentConfig _config;

    public BaseRegistryService(DeploymentConfig config) => _config = config;

    private AppDbContext CreateContext() => AppDbContextFactory.Create(_config);

    /// <summary>Liste les bases enregistrées, triées par libellé.</summary>
    public async Task<List<SageBase>> GetBasesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        return await db.SageBases.AsNoTracking().OrderBy(b => b.Label).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Enregistre une base. Lève <see cref="InvalidOperationException"/> si la base comptable
    /// est déjà présente (unicité). Journalise l'ajout.
    /// </summary>
    public async Task<SageBase> AddBaseAsync(SageBase baseToAdd, string userName,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var key = baseToAdd.ComptableName.Trim();
        bool exists = await db.SageBases.AnyAsync(b => b.ComptableName == key, cancellationToken);
        if (exists)
            throw new InvalidOperationException($"Cette base est déjà enregistrée ({key}).");

        baseToAdd.ComptableName = key;
        baseToAdd.CreatedUtc = DateTime.UtcNow;
        baseToAdd.CreatedBy = userName;
        db.SageBases.Add(baseToAdd);

        db.Journal.Add(new JournalEntry
        {
            TimestampUtc = DateTime.UtcNow,
            UserName = userName,
            Category = "Base",
            Action = "Ajout",
            Details = $"Base « {baseToAdd.Label} » ({baseToAdd.RaisonSociale ?? key}) enregistrée.",
            SageBaseRef = baseToAdd.Label
        });

        await db.SaveChangesAsync(cancellationToken);
        return baseToAdd;
    }

    /// <summary>Supprime une base du registre et journalise la suppression (journal général).</summary>
    public async Task DeleteBaseAsync(int id, string userName, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var entity = await db.SageBases.FindAsync([id], cancellationToken);
        if (entity is null) return;

        db.SageBases.Remove(entity);
        db.Journal.Add(new JournalEntry
        {
            TimestampUtc = DateTime.UtcNow,
            UserName = userName,
            Category = "Base",
            Action = "Suppression",
            Details = $"Base « {entity.Label} » ({entity.RaisonSociale ?? entity.ComptableName}) supprimée.",
            SageBaseRef = entity.Label
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
