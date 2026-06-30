using System;
using System.Collections.Generic;
using System.Linq;
using Sage100.Integration.Contracts;
using Sage100.Integration.Core.Sources;

namespace Sage100.Integration.Core.Mapping;

/// <summary>Anomalie de mapping rattachée à une ligne source.</summary>
public sealed class MappingIssue
{
    public int RowNumber { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>Résultat de l'application d'un profil de mapping à une source.</summary>
public sealed class MappingOutcome
{
    /// <summary>Requête prête à être envoyée au worker (lignes valides uniquement).</summary>
    public ImportRequest Request { get; set; } = new();

    /// <summary>Lignes rejetées avant écriture (champ requis manquant, conversion impossible).</summary>
    public List<MappingIssue> Issues { get; set; } = new();
}

/// <summary>
/// Transforme une <see cref="SourceTable"/> en <see cref="ImportRequest"/> selon un
/// <see cref="MappingProfile"/>. Pour les domaines « document », les lignes sont
/// regroupées par <see cref="MappingProfile.DocumentKeyColumn"/> : la première ligne
/// de chaque groupe alimente l'en-tête, toutes alimentent les lignes de détail.
/// </summary>
public sealed class MappingEngine
{
    public MappingOutcome Build(SourceTable source, MappingProfile profile, ImportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(profile);

        return IsDocumentDomain(profile.Domain)
            ? BuildDocuments(source, profile, options)
            : BuildFlat(source, profile, options);
    }

    private static bool IsDocumentDomain(SageDomain domain) => domain is
        SageDomain.DocumentVente or SageDomain.DocumentAchat or
        SageDomain.DocumentStock or SageDomain.DocumentInterne;

    private MappingOutcome BuildFlat(SourceTable source, MappingProfile profile, ImportOptions? options)
    {
        var outcome = new MappingOutcome
        {
            Request = new ImportRequest { Domain = profile.Domain, Options = options ?? new ImportOptions() }
        };

        foreach (var row in source.Rows)
        {
            if (TryMapRow(row, profile.HeaderMappings, outcome.Issues, out var importRow))
                outcome.Request.Rows.Add(importRow);
        }

        return outcome;
    }

    private MappingOutcome BuildDocuments(SourceTable source, MappingProfile profile, ImportOptions? options)
    {
        var outcome = new MappingOutcome
        {
            Request = new ImportRequest { Domain = profile.Domain, Options = options ?? new ImportOptions() }
        };

        var key = profile.DocumentKeyColumn;
        if (string.IsNullOrWhiteSpace(key))
        {
            outcome.Issues.Add(new MappingIssue { RowNumber = 0, Message = "DocumentKeyColumn est requise pour importer des documents." });
            return outcome;
        }

        // Préserve l'ordre d'apparition des documents.
        var groups = new Dictionary<string, List<SourceRow>>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();
        foreach (var row in source.Rows)
        {
            var keyValue = row[key]?.ToString();
            if (string.IsNullOrWhiteSpace(keyValue))
            {
                outcome.Issues.Add(new MappingIssue { RowNumber = row.RowNumber, Message = $"Colonne clé « {key} » vide." });
                continue;
            }
            if (!groups.TryGetValue(keyValue, out var list))
            {
                list = new List<SourceRow>();
                groups[keyValue] = list;
                order.Add(keyValue);
            }
            list.Add(row);
        }

        foreach (var keyValue in order)
        {
            var rowsForDoc = groups[keyValue];
            var headerSource = rowsForDoc[0];
            if (!TryMapRow(headerSource, profile.HeaderMappings, outcome.Issues, out var header))
                continue;

            bool linesOk = true;
            foreach (var lineSource in rowsForDoc)
            {
                if (TryMapRow(lineSource, profile.LineMappings, outcome.Issues, out var line))
                    header.Lines.Add(line);
                else
                    linesOk = false;
            }

            if (linesOk && header.Lines.Count > 0)
                outcome.Request.Rows.Add(header);
        }

        return outcome;
    }

    private static bool TryMapRow(SourceRow source, IEnumerable<FieldMapping> mappings,
        List<MappingIssue> issues, out ImportRow result)
    {
        result = new ImportRow { RowNumber = source.RowNumber };
        bool ok = true;

        foreach (var map in mappings)
        {
            object? raw = map.SourceColumn is not null ? source[map.SourceColumn] : null;
            if (raw is null && map.DefaultValue is not null)
                raw = map.DefaultValue;

            if (raw is null || (raw is string s && string.IsNullOrWhiteSpace(s)))
            {
                if (map.Required)
                {
                    issues.Add(new MappingIssue
                    {
                        RowNumber = source.RowNumber,
                        Message = $"Champ requis « {map.SageProperty} » manquant (colonne « {map.SourceColumn} »)."
                    });
                    ok = false;
                }
                continue;
            }

            try
            {
                result.Fields[map.SageProperty] = ValueConverter.Convert(raw, map.ValueType);
            }
            catch (ValueConversionException ex)
            {
                issues.Add(new MappingIssue
                {
                    RowNumber = source.RowNumber,
                    Message = $"{map.SageProperty} : {ex.Message}"
                });
                ok = false;
            }
        }

        return ok;
    }
}
