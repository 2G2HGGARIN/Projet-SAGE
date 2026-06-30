using System;
using System.Runtime.InteropServices;
using Sage100.Integration.Contracts;

namespace Sage100.Integration.ObjetsMetiers.Com;

/// <summary>
/// Détient les objets Application ouverts (comptable et, optionnellement, commerciale)
/// pour la durée d'une session d'import. Encapsule la séquence d'ouverture documentée :
/// affecter <c>Name</c>/serveur, <c>Loggable</c>, puis <c>Open()</c> ; pour la commerciale,
/// lier <c>CptaApplication</c> avant <c>Open()</c>.
/// Toutes ses méthodes doivent être appelées sur le thread STA (cf. <c>StaExecutor</c>).
/// </summary>
public sealed class SageSession : IDisposable
{
    private readonly SageComActivator _activator;

    /// <summary>Application comptable ouverte (BSCPTAApplication100c), ou null.</summary>
    public dynamic? Comptable { get; private set; }

    /// <summary>Application commerciale ouverte (BSCIALApplication100c), ou null.</summary>
    public dynamic? Commerciale { get; private set; }

    public bool IsOpen => Comptable is not null;

    public SageSession(SageComActivator activator) => _activator = activator;

    public ConnectionResult Open(SageConnectionInfo info)
    {
        Close();

        // --- Base comptable (toujours requise) ---
        dynamic cpta = _activator.CreateComptableApplication();
        ApplyConnection(cpta, info.ComptableName, info);
        cpta.Open();
        Comptable = cpta;

        var result = new ConnectionResult { Success = true, Message = "Base comptable ouverte." };

        // --- Base commerciale (optionnelle) ---
        if (!string.IsNullOrWhiteSpace(info.CommercialeName))
        {
            dynamic cial = _activator.CreateCommercialeApplication();
            ApplyConnection(cial, info.CommercialeName!, info);
            // La commerciale exige sa base comptable liée et ouverte.
            cial.CptaApplication = cpta;
            cial.Open();
            Commerciale = cial;
            result.CommercialeOpened = true;
            result.Message = "Bases comptable et commerciale ouvertes.";
        }

        return result;
    }

    private static void ApplyConnection(dynamic app, string name, SageConnectionInfo info)
    {
        app.Name = name;
        if (!string.IsNullOrWhiteSpace(info.CompanyServer))
            app.CompanyServer = info.CompanyServer;
        if (!string.IsNullOrWhiteSpace(info.CompanyDatabaseName))
            app.CompanyDatabaseName = info.CompanyDatabaseName;
        if (!string.IsNullOrWhiteSpace(info.UserName))
        {
            app.Loggable.UserName = info.UserName;
            app.Loggable.UserPwd = info.UserPassword ?? string.Empty;
        }
    }

    public void Close()
    {
        TryClose(Commerciale);
        Commerciale = null;
        TryClose(Comptable);
        Comptable = null;
    }

    private static void TryClose(dynamic? app)
    {
        if (app is null) return;
        try { app.Close(); }
        catch { /* déjà fermée / non ouverte */ }
        finally
        {
            object com = (object)app;
            if (Marshal.IsComObject(com))
                Marshal.FinalReleaseComObject(com);
        }
    }

    public void Dispose() => Close();
}
