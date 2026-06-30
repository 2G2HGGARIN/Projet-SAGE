using System;

namespace Sage100.Integration.Data.Entities;

/// <summary>
/// Entrée d'audit (journal). Magasin unique : le « journal général » est l'ensemble des
/// entrées ; le « journal par base » est ce même magasin filtré sur <see cref="SageBaseRef"/>.
/// </summary>
public sealed class JournalEntry
{
    public int Id { get; set; }

    public DateTime TimestampUtc { get; set; }

    /// <summary>Utilisateur à l'origine de l'action (UserName), ou « système ».</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>Catégorie : Auth, Base, Paramètres, Système…</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Action : Connexion, Ajout, Modification, Suppression…</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Détails libres (avant/après, message).</summary>
    public string Details { get; set; } = string.Empty;

    /// <summary>
    /// Référence de la base Sage concernée (ex. raison sociale + serveur), ou null pour une
    /// entrée générale non rattachée à une base.
    /// </summary>
    public string? SageBaseRef { get; set; }
}
