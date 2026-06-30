using System.Collections.Generic;

namespace Sage100.Integration.Contracts;

/// <summary>
/// Une ligne source normalisée : ses champs sont déjà mappés sur les noms de
/// propriétés Objets Métiers (ex. clé = <c>"AR_Ref"</c>). Le worker se contente
/// d'affecter chaque clé/valeur sur l'objet métier puis d'appeler <c>Write()</c>.
/// </summary>
public sealed class ImportRow
{
    /// <summary>Index 1-based de la ligne dans la source (pour le rapport).</summary>
    public int RowNumber { get; set; }

    /// <summary>Champs mappés : propriété Sage → valeur.</summary>
    public Dictionary<string, object?> Fields { get; set; } = new();

    /// <summary>
    /// Lignes de détail (en-tête de document → lignes). Vide pour les domaines plats
    /// (articles, tiers, écritures).
    /// </summary>
    public List<ImportRow> Lines { get; set; } = new();
}

/// <summary>Options globales d'une exécution d'import.</summary>
public sealed class ImportOptions
{
    /// <summary>Si vrai, on valide sans écrire (dry-run / contrôle).</summary>
    public bool DryRun { get; set; }

    /// <summary>Si vrai, met à jour l'objet existant ; sinon échoue sur doublon.</summary>
    public bool UpdateExisting { get; set; }

    /// <summary>Arrêter au premier échec plutôt que poursuivre ligne par ligne.</summary>
    public bool StopOnFirstError { get; set; }
}

/// <summary>Requête d'import d'un lot de lignes pour un domaine donné.</summary>
public sealed class ImportRequest
{
    public SageDomain Domain { get; set; }
    public List<ImportRow> Rows { get; set; } = new();
    public ImportOptions Options { get; set; } = new();
}

/// <summary>Résultat d'import d'une ligne.</summary>
public sealed class ImportRowResult
{
    public int RowNumber { get; set; }
    public bool Success { get; set; }

    /// <summary>Identifiant de l'objet créé/mis à jour (référence, n° de pièce…).</summary>
    public string? Identifier { get; set; }

    /// <summary>Messages d'erreur (issus de l'exception COM ou de IFailInfoCol).</summary>
    public List<string> Errors { get; set; } = new();
}

/// <summary>Résultat agrégé d'une exécution d'import.</summary>
public sealed class ImportResult
{
    public List<ImportRowResult> Rows { get; set; } = new();
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
}

/// <summary>Résultat d'un test/ouverture de connexion.</summary>
public sealed class ConnectionResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }

    /// <summary>Vrai si la base commerciale a aussi été ouverte.</summary>
    public bool CommercialeOpened { get; set; }
}
