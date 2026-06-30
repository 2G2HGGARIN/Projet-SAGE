using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Sage100.Integration.Core.Sources;

/// <summary>
/// Lecteur de fichiers texte délimités : tabulation (<c>\t</c>) ou point-virgule (<c>;</c>).
/// La première ligne non vide est l'en-tête. Gère les champs entre guillemets et les
/// guillemets échappés (<c>""</c>) au standard CSV/RFC 4180.
/// </summary>
public sealed class DelimitedTextSourceReader : ISourceReader
{
    private readonly string _path;
    private readonly char _delimiter;
    private readonly Encoding _encoding;

    public DelimitedTextSourceReader(string path, char delimiter, Encoding? encoding = null)
    {
        _path = path ?? throw new ArgumentNullException(nameof(path));
        _delimiter = delimiter;
        // Par défaut : encodage du système (Windows-1252 fréquent pour les exports Sage).
        _encoding = encoding ?? Encoding.GetEncoding(1252);
    }

    /// <summary>Crée un lecteur tabulé.</summary>
    public static DelimitedTextSourceReader Tab(string path, Encoding? encoding = null)
        => new(path, '\t', encoding);

    /// <summary>Crée un lecteur point-virgule.</summary>
    public static DelimitedTextSourceReader Semicolon(string path, Encoding? encoding = null)
        => new(path, ';', encoding);

    public SourceTable Read()
    {
        using var reader = new StreamReader(_path, _encoding);
        var text = reader.ReadToEnd();
        return Parse(text, _delimiter);
    }

    /// <summary>Parse exposé pour les tests (sans I/O).</summary>
    public static SourceTable Parse(string text, char delimiter)
    {
        var records = SplitRecords(text, delimiter);
        if (records.Count == 0)
            return new SourceTable(Array.Empty<string>(), Array.Empty<SourceRow>());

        var columns = records[0];
        var rows = new List<SourceRow>(records.Count - 1);

        for (int i = 1; i < records.Count; i++)
        {
            var fields = records[i];
            var values = new Dictionary<string, object?>(columns.Count, StringComparer.OrdinalIgnoreCase);
            for (int c = 0; c < columns.Count; c++)
            {
                var value = c < fields.Count ? fields[c] : null;
                values[columns[c]] = string.IsNullOrEmpty(value) ? null : value;
            }
            rows.Add(new SourceRow(i, values));
        }

        return new SourceTable(columns, rows);
    }

    private static List<List<string>> SplitRecords(string text, char delimiter)
    {
        var records = new List<List<string>>();
        var current = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;
        bool sawAnyChar = false;

        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];

            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else field.Append(ch);
                continue;
            }

            switch (ch)
            {
                case '"':
                    inQuotes = true;
                    sawAnyChar = true;
                    break;
                case '\r':
                    break; // normalisé via \n
                case '\n':
                    current.Add(field.ToString());
                    field.Clear();
                    if (sawAnyChar || current.Count > 1 || current[0].Length > 0)
                        records.Add(current);
                    current = new List<string>();
                    sawAnyChar = false;
                    break;
                default:
                    if (ch == delimiter)
                    {
                        current.Add(field.ToString());
                        field.Clear();
                    }
                    else
                    {
                        field.Append(ch);
                    }
                    sawAnyChar = true;
                    break;
            }
        }

        // Dernier enregistrement sans saut de ligne final.
        if (field.Length > 0 || current.Count > 0 || sawAnyChar)
        {
            current.Add(field.ToString());
            bool nonEmpty = current.Count > 1 || current[0].Length > 0;
            if (nonEmpty) records.Add(current);
        }

        return records;
    }
}
