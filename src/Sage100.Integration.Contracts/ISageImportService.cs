using System.Threading;
using System.Threading.Tasks;

namespace Sage100.Integration.Contracts;

/// <summary>
/// Service d'intégration Sage exécuté <b>en process</b> (application x86 unique). Les
/// méthodes asynchrones reflètent le fait que les opérations COM sont déportées sur un
/// thread STA dédié (cf. <c>StaExecutor</c>) afin de ne pas figer l'interface.
/// L'écriture passe exclusivement par les Objets Métiers ; la lecture peut, elle,
/// emprunter une voie SQL directe (cf. <c>SageSqlReader</c>).
/// </summary>
public interface ISageImportService
{
    /// <summary>Ouvre la base comptable (et la commerciale si fournie).</summary>
    Task<ConnectionResult> OpenAsync(SageConnectionInfo connection, CancellationToken cancellationToken = default);

    /// <summary>Ferme proprement les bases ouvertes.</summary>
    Task CloseAsync(CancellationToken cancellationToken = default);

    /// <summary>Importe un lot de lignes pour un domaine. Traite ligne par ligne.</summary>
    Task<ImportResult> ImportAsync(ImportRequest request, CancellationToken cancellationToken = default);

    /// <summary>Renvoie un diagnostic (présence d'Objets100c, bitness, état de session).</summary>
    Task<string> PingAsync(CancellationToken cancellationToken = default);
}
