using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace Sage100.Integration.ObjetsMetiers;

/// <summary>
/// Lecture <b>directe en SQL</b> de la base Sage, pour la <i>consultation</i> uniquement :
/// contrôles de pré-import (l'article/tiers référencé existe-t-il ?), comptages, chargement
/// de listes de référence. Plus rapide que de passer par les Objets Métiers. Conformément à
/// la règle métier, <b>toute écriture reste interdite par cette voie</b> : seules les
/// requêtes de lecture sont exposées.
/// </summary>
public sealed class SageSqlReader
{
    private readonly string _connectionString;

    public SageSqlReader(string connectionString)
        => _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));

    /// <summary>
    /// Construit une chaîne de connexion SQL Server vers la base Sage à partir du serveur et
    /// du nom de base, en authentification intégrée (Windows) par défaut.
    /// </summary>
    public static string BuildConnectionString(string server, string database, bool trusted = true)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = server,
            InitialCatalog = database,
            TrustServerCertificate = true,
            IntegratedSecurity = trusted
        };
        return builder.ConnectionString;
    }

    /// <summary>Teste l'existence d'une valeur de clé dans une table (requête paramétrée).</summary>
    public async Task<bool> ExistsAsync(string table, string keyColumn, string keyValue,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifier(table);
        ValidateIdentifier(keyColumn);

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            $"SELECT TOP 1 1 FROM [{table}] WHERE [{keyColumn}] = @key", connection);
        command.Parameters.Add(new SqlParameter("@key", SqlDbType.NVarChar) { Value = keyValue });
        var found = await command.ExecuteScalarAsync(cancellationToken);
        return found is not null;
    }

    /// <summary>Exécute une requête scalaire arbitraire en lecture (SELECT).</summary>
    public async Task<object?> ScalarAsync(string selectQuery, CancellationToken cancellationToken = default)
    {
        EnsureReadOnly(selectQuery);
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(selectQuery, connection) { CommandTimeout = 120 };
        return await command.ExecuteScalarAsync(cancellationToken);
    }

    // Les noms de table/colonne proviennent du code (référentiel Sage), pas de saisie libre,
    // mais on garde un garde-fou simple contre tout caractère inattendu.
    private static void ValidateIdentifier(string identifier)
    {
        foreach (var c in identifier)
            if (!char.IsLetterOrDigit(c) && c != '_')
                throw new ArgumentException($"Identifiant SQL invalide : « {identifier} ».");
    }

    private static void EnsureReadOnly(string query)
    {
        var trimmed = query.TrimStart();
        if (!trimmed.StartsWith("select", StringComparison.OrdinalIgnoreCase)
            && !trimmed.StartsWith("with", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("SageSqlReader n'autorise que des requêtes de lecture (SELECT).");
    }
}
