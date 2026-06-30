using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;

namespace Sage100.Integration.Core.Sources;

/// <summary>
/// Lecteur d'une source SQL Server externe : exécute une requête (ou lit une table/vue)
/// et normalise le résultat. Le mapping entre les colonnes renvoyées et les propriétés
/// Sage est défini séparément dans un profil de mapping.
/// </summary>
public sealed class SqlSourceReader : ISourceReader
{
    private readonly string _connectionString;
    private readonly string _query;

    public SqlSourceReader(string connectionString, string query)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        _query = query ?? throw new ArgumentNullException(nameof(query));
    }

    public SourceTable Read()
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var command = new SqlCommand(_query, connection) { CommandTimeout = 300 };
        using var reader = command.ExecuteReader();

        var columns = new List<string>(reader.FieldCount);
        for (int i = 0; i < reader.FieldCount; i++)
            columns.Add(reader.GetName(i));

        var rows = new List<SourceRow>();
        int rowNumber = 0;
        while (reader.Read())
        {
            rowNumber++;
            var values = new Dictionary<string, object?>(columns.Count, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < columns.Count; i++)
            {
                var value = reader.GetValue(i);
                values[columns[i]] = value is DBNull ? null : value;
            }
            rows.Add(new SourceRow(rowNumber, values));
        }

        return new SourceTable(columns, rows);
    }
}
