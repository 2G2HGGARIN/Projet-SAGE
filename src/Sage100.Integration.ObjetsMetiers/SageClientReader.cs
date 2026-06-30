using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Sage100.Integration.Contracts;

namespace Sage100.Integration.ObjetsMetiers;

/// <summary>
/// Lecture des clients (F_COMPTET, CT_Type = 0) d'une base Sage <b>en SQL direct</b>
/// (consultation). Conforme à la règle : lecture en SQL, écriture par les Objets Métiers.
/// </summary>
public sealed class SageClientReader
{
    private readonly string _connectionString;

    public SageClientReader(string connectionString) => _connectionString = connectionString;

    /// <summary>Construit le lecteur à partir du serveur et de la base SQL Sage.</summary>
    public static SageClientReader ForBase(string server, string database)
        => new(SageSqlReader.BuildConnectionString(server, database));

    public async Task<List<SageClient>> GetClientsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT CT_Num, CT_Intitule, CT_Adresse, CT_Complement, CT_CodePostal,
       CT_Ville, CT_Pays, CT_Siret, CT_Ape, CT_Identifiant
FROM F_COMPTET
WHERE CT_Type = 0
ORDER BY CT_Intitule";

        var clients = new List<SageClient>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 120 };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            clients.Add(new SageClient
            {
                Numero = reader.GetString(0).Trim(),
                Intitule = Str(reader, 1),
                Adresse = NullableStr(reader, 2),
                Complement = NullableStr(reader, 3),
                CodePostal = NullableStr(reader, 4),
                Ville = NullableStr(reader, 5),
                Pays = NullableStr(reader, 6),
                Siret = NullableStr(reader, 7),
                Ape = NullableStr(reader, 8),
                IdentifiantTva = NullableStr(reader, 9)
            });
        }
        return clients;
    }

    private static string Str(SqlDataReader r, int i) => r.IsDBNull(i) ? string.Empty : r.GetString(i).Trim();

    private static string? NullableStr(SqlDataReader r, int i)
    {
        if (r.IsDBNull(i)) return null;
        var v = r.GetString(i).Trim();
        return v.Length == 0 ? null : v;
    }
}
