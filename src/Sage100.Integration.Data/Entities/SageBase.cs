using System;

namespace Sage100.Integration.Data.Entities;

/// <summary>
/// Base Sage enregistrée dans le registre (persistée en base applicative). Référence une
/// base Sage située sur une instance SQL donnée ; le registre est indépendant du mode de
/// déploiement et peut pointer N bases sur N instances. L'unicité empêche d'enregistrer
/// deux fois la même base.
/// </summary>
public sealed class SageBase
{
    public int Id { get; set; }

    /// <summary>Libellé convivial saisi par l'utilisateur (ex. « Bijou »).</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Raison sociale lue dans P_DOSSIER.D_RaisonSoc (affichage).</summary>
    public string? RaisonSociale { get; set; }

    /// <summary>Base comptable (.mae ou nom) — clé d'unicité.</summary>
    public string ComptableName { get; set; } = string.Empty;

    /// <summary>Base commerciale (.gcm ou nom), optionnelle.</summary>
    public string? CommercialeName { get; set; }

    /// <summary>Serveur\instance SQL hébergeant la base Sage.</summary>
    public string? CompanyServer { get; set; }

    /// <summary>Nom de la base SQL Sage.</summary>
    public string? CompanyDatabaseName { get; set; }

    /// <summary>Utilisateur Sage.</summary>
    public string? SageUser { get; set; }

    /// <summary>Mot de passe Sage (sensible : à chiffrer ultérieurement via DPAPI).</summary>
    public string? SagePassword { get; set; }

    public DateTime CreatedUtc { get; set; }

    /// <summary>Utilisateur de l'outil ayant enregistré la base.</summary>
    public string CreatedBy { get; set; } = string.Empty;
}
