using System.Collections.Generic;

namespace Sage100.Integration.Core.Sources;

/// <summary>
/// Représentation tabulaire, indépendante du format, d'une source de données à
/// importer (fichier Excel, texte délimité, requête SQL externe). Les colonnes
/// portent leur nom d'origine ; le mapping vers les propriétés Sage est une étape
/// ultérieure (voir <c>Mapping.MappingEngine</c>).
/// </summary>
public sealed class SourceTable
{
    public SourceTable(IReadOnlyList<string> columns, IReadOnlyList<SourceRow> rows)
    {
        Columns = columns;
        Rows = rows;
    }

    /// <summary>Noms des colonnes, dans l'ordre.</summary>
    public IReadOnlyList<string> Columns { get; }

    /// <summary>Lignes de données.</summary>
    public IReadOnlyList<SourceRow> Rows { get; }
}

/// <summary>Une ligne de la source : valeurs indexées par nom de colonne.</summary>
public sealed class SourceRow
{
    public SourceRow(int rowNumber, IReadOnlyDictionary<string, object?> values)
    {
        RowNumber = rowNumber;
        Values = values;
    }

    /// <summary>Numéro de ligne 1-based (hors en-tête) pour le rapport d'erreurs.</summary>
    public int RowNumber { get; }

    /// <summary>Valeurs de la ligne, clé = nom de colonne.</summary>
    public IReadOnlyDictionary<string, object?> Values { get; }

    public object? this[string column] => Values.TryGetValue(column, out var v) ? v : null;
}
