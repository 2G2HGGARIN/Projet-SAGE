using System.Collections.Generic;
using Sage100.Integration.Contracts;

namespace Sage100.Integration.Core.Mapping;

/// <summary>
/// Type cible d'une valeur, utilisé pour convertir la donnée source (souvent texte)
/// vers le type attendu par la propriété Objet Métier avant l'appel COM tardif.
/// </summary>
public enum SageValueType
{
    String,
    Integer,
    Decimal,
    Boolean,
    DateTime
}

/// <summary>
/// Correspondance d'un champ : colonne source → propriété Objet Métier (ex.
/// <c>"Reference"</c> → <c>"AR_Ref"</c>). Une valeur par défaut peut être appliquée
/// quand la colonne source est absente ou vide.
/// </summary>
public sealed class FieldMapping
{
    public FieldMapping(string sageProperty, string? sourceColumn = null,
        SageValueType valueType = SageValueType.String, bool required = false,
        string? defaultValue = null)
    {
        SageProperty = sageProperty;
        SourceColumn = sourceColumn;
        ValueType = valueType;
        Required = required;
        DefaultValue = defaultValue;
    }

    /// <summary>Nom de la propriété Objet Métier cible (ex. <c>AR_Ref</c>).</summary>
    public string SageProperty { get; set; }

    /// <summary>Nom de la colonne source. Null si la valeur vient de <see cref="DefaultValue"/>.</summary>
    public string? SourceColumn { get; set; }

    /// <summary>Type cible pour la conversion.</summary>
    public SageValueType ValueType { get; set; }

    /// <summary>Si vrai, une valeur manquante invalide la ligne.</summary>
    public bool Required { get; set; }

    /// <summary>Valeur (texte) appliquée à défaut de valeur source.</summary>
    public string? DefaultValue { get; set; }
}

/// <summary>
/// Profil de mapping pour un domaine : ensemble de correspondances pour l'en-tête
/// et, pour les documents, pour les lignes regroupées par une colonne clé.
/// </summary>
public sealed class MappingProfile
{
    public string Name { get; set; } = string.Empty;

    public SageDomain Domain { get; set; }

    /// <summary>Correspondances de l'objet principal (article, tiers, en-tête de document…).</summary>
    public List<FieldMapping> HeaderMappings { get; set; } = new();

    /// <summary>Correspondances des lignes de détail (documents). Vide pour les domaines plats.</summary>
    public List<FieldMapping> LineMappings { get; set; } = new();

    /// <summary>
    /// Colonne source dont la valeur regroupe les lignes d'un même document
    /// (ex. <c>"NumeroPiece"</c>). Requise pour importer des documents multi-lignes.
    /// </summary>
    public string? DocumentKeyColumn { get; set; }
}
