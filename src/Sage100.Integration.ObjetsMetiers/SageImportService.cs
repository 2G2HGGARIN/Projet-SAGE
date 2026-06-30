using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Sage100.Integration.Contracts;
using Sage100.Integration.ObjetsMetiers.Com;
using Sage100.Integration.ObjetsMetiers.Handlers;

namespace Sage100.Integration.ObjetsMetiers;

/// <summary>
/// Implémentation <b>en process</b> du service d'intégration. Héberge la session Sage et
/// les handlers par domaine, et déporte toute opération COM sur un thread STA dédié
/// (<see cref="StaExecutor"/>). Remplace l'ancien worker + IPC : l'application étant
/// désormais entièrement x86, les Objets Métiers sont appelés directement en mémoire.
/// </summary>
public sealed class SageImportService : ISageImportService, IDisposable
{
    private readonly StaExecutor _sta = new();
    private readonly SageSession _session;
    private readonly SageComActivator _activator;
    private readonly Dictionary<SageDomain, IImportHandler> _handlers;

    public SageImportService(SageComActivator? activator = null)
    {
        _activator = activator ?? SageComActivator.FromConfig();
        _session = new SageSession(_activator);
        _handlers = new Dictionary<SageDomain, IImportHandler>
        {
            [SageDomain.Article] = new ArticleImportHandler(),
            // Domaines suivants (Tiers, Documents, Écritures) : phases ultérieures.
        };
    }

    public Task<ConnectionResult> OpenAsync(SageConnectionInfo connection, CancellationToken cancellationToken = default)
        => _sta.RunAsync(() =>
        {
            try { return _session.Open(connection); }
            catch (Exception ex) { return new ConnectionResult { Success = false, Message = Describe(ex) }; }
        });

    public Task CloseAsync(CancellationToken cancellationToken = default)
        => _sta.RunAsync(() => _session.Close());

    public Task<ImportResult> ImportAsync(ImportRequest request, CancellationToken cancellationToken = default)
        => _sta.RunAsync(() => RunImport(request, cancellationToken));

    private ImportResult RunImport(ImportRequest request, CancellationToken cancellationToken)
    {
        var result = new ImportResult();

        if (!_session.IsOpen)
        {
            result.Rows.Add(new ImportRowResult { RowNumber = 0, Success = false, Errors = { "Aucune base ouverte." } });
            result.FailureCount = 1;
            return result;
        }

        if (!_handlers.TryGetValue(request.Domain, out var handler))
        {
            result.Rows.Add(new ImportRowResult { RowNumber = 0, Success = false, Errors = { $"Domaine non supporté : {request.Domain}." } });
            result.FailureCount = 1;
            return result;
        }

        foreach (var row in request.Rows)
        {
            if (cancellationToken.IsCancellationRequested) break;
            var rowResult = handler.Import(_session, row, request.Options);
            result.Rows.Add(rowResult);
            if (rowResult.Success) result.SuccessCount++;
            else
            {
                result.FailureCount++;
                if (request.Options.StopOnFirstError) break;
            }
        }

        return result;
    }

    public Task<string> PingAsync(CancellationToken cancellationToken = default)
        => _sta.RunAsync(() =>
        {
            var bitness = Environment.Is64BitProcess ? "x64 ⚠️ (doit être x86)" : "x86 ✓";
            var open = _session.IsOpen ? "session ouverte" : "aucune session";
            var cpta = Type.GetTypeFromProgID(_activator.ComptableProgId) is not null;
            var cial = Type.GetTypeFromProgID(_activator.CommercialeProgId) is not null;
            return
                $"Process : {bitness} · {open}.\n" +
                $"ProgID comptable « {_activator.ComptableProgId} » : {(cpta ? "trouvé ✓" : "INTROUVABLE ✗")}\n" +
                $"ProgID commercial « {_activator.CommercialeProgId} » : {(cial ? "trouvé ✓" : "INTROUVABLE ✗")}";
        });

    private static string Describe(Exception ex)
    {
        var inner = ex.InnerException ?? ex;
        return inner is COMException com
            ? $"Erreur Sage (HRESULT 0x{com.HResult:X8}) : {com.Message}"
            : inner.Message;
    }

    public void Dispose()
    {
        try { _sta.RunAsync(() => _session.Dispose()).Wait(TimeSpan.FromSeconds(5)); }
        catch { /* best effort */ }
        _sta.Dispose();
    }
}
