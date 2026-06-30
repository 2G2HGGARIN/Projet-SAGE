using System;
using System.IO;
using System.Text.Json;

namespace Sage100.Integration.ObjetsMetiers.Com;

/// <summary>
/// Active les classes Application des Objets Métiers par <b>liaison tardive</b>
/// (IDispatch via <c>dynamic</c>), à partir de leur ProgID. Cela évite de référencer
/// l'assembly d'interop au moment de la compilation : l'application se compile sur tout
/// poste et ne requiert <c>Objets100c.dll</c> (enregistré) qu'à l'exécution.
/// </summary>
public sealed class SageComActivator
{
    public string ComptableProgId { get; }
    public string CommercialeProgId { get; }

    public SageComActivator(string comptableProgId, string commercialeProgId)
    {
        ComptableProgId = comptableProgId;
        CommercialeProgId = commercialeProgId;
    }

    /// <summary>Charge les ProgID depuis <c>sage.progids.json</c> situé à côté de l'exécutable.</summary>
    public static SageComActivator FromConfig(string? basePath = null)
    {
        basePath ??= AppContext.BaseDirectory;
        var path = Path.Combine(basePath, "sage.progids.json");
        if (File.Exists(path))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            var cpta = root.TryGetProperty("comptableProgId", out var c) ? c.GetString() : null;
            var cial = root.TryGetProperty("commercialeProgId", out var m) ? m.GetString() : null;
            return new SageComActivator(
                cpta ?? "Objets100c.BSCPTAApplication100c",
                cial ?? "Objets100c.BSCIALApplication100c");
        }
        return new SageComActivator("Objets100c.BSCPTAApplication100c", "Objets100c.BSCIALApplication100c");
    }

    public dynamic CreateComptableApplication() => CreateByProgId(ComptableProgId);

    public dynamic CreateCommercialeApplication() => CreateByProgId(CommercialeProgId);

    private static dynamic CreateByProgId(string progId)
    {
        var type = Type.GetTypeFromProgID(progId, throwOnError: false);
        if (type is null)
            throw new InvalidOperationException(
                $"ProgID COM introuvable : « {progId} ». Vérifiez qu'Objets100c.dll est installé et enregistré, " +
                $"et que le ProgID est correct dans sage.progids.json. L'application doit s'exécuter en 32 bits (x86).");

        var instance = Activator.CreateInstance(type);
        if (instance is null)
            throw new InvalidOperationException($"Échec de l'instanciation de « {progId} ».");
        return instance;
    }
}
