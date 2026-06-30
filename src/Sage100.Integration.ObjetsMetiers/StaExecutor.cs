using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Sage100.Integration.ObjetsMetiers;

/// <summary>
/// Exécute des actions sur un <b>unique thread STA dédié</b>. Les objets COM des Objets
/// Métiers ont une affinité d'appartement (STA) : ils doivent être créés ET appelés
/// depuis le même thread. Comme l'application est désormais mono-process (x86), on
/// héberge le COM ici, hors du thread d'UI, afin de ne pas figer l'interface pendant
/// un import. Les pages appellent <see cref="RunAsync{T}"/> et attendent la Task.
/// </summary>
public sealed class StaExecutor : IDisposable
{
    private readonly BlockingCollection<Action> _queue = new();
    private readonly Thread _thread;

    public StaExecutor()
    {
        _thread = new Thread(Loop) { IsBackground = true, Name = "Sage-OM-STA" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    private void Loop()
    {
        foreach (var action in _queue.GetConsumingEnumerable())
        {
            try { action(); }
            catch { /* l'action encapsule déjà ses erreurs dans sa TaskCompletionSource */ }
        }
    }

    /// <summary>Exécute <paramref name="func"/> sur le thread STA et renvoie son résultat.</summary>
    public Task<T> RunAsync<T>(Func<T> func)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (_queue.IsAddingCompleted)
        {
            tcs.SetException(new ObjectDisposedException(nameof(StaExecutor)));
            return tcs.Task;
        }
        _queue.Add(() =>
        {
            try { tcs.SetResult(func()); }
            catch (Exception ex) { tcs.SetException(ex); }
        });
        return tcs.Task;
    }

    /// <summary>Exécute une action sans résultat sur le thread STA.</summary>
    public Task RunAsync(Action action) => RunAsync(() => { action(); return true; });

    public void Dispose()
    {
        _queue.CompleteAdding();
        if (_thread.IsAlive && Thread.CurrentThread != _thread)
            _thread.Join(TimeSpan.FromSeconds(5));
        _queue.Dispose();
    }
}
