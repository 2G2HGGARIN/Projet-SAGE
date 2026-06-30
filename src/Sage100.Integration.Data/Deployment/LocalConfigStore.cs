using System;
using System.IO;
using System.Text.Json;

namespace Sage100.Integration.Data.Deployment;

/// <summary>
/// Lit/écrit la <see cref="DeploymentConfig"/> dans un fichier JSON local au poste
/// (<c>%LOCALAPPDATA%\Sage100.Integration\deployment.json</c>). L'absence de ce fichier
/// signifie « premier lancement, pas encore configuré ».
/// </summary>
public sealed class LocalConfigStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public string ConfigPath { get; }

    public LocalConfigStore(string? overridePath = null)
    {
        ConfigPath = overridePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Sage100.Integration", "deployment.json");
    }

    public bool IsConfigured => File.Exists(ConfigPath);

    public DeploymentConfig? Load()
    {
        if (!IsConfigured) return null;
        var json = File.ReadAllText(ConfigPath);
        return JsonSerializer.Deserialize<DeploymentConfig>(json, Json);
    }

    public void Save(DeploymentConfig config)
    {
        var dir = Path.GetDirectoryName(ConfigPath)!;
        Directory.CreateDirectory(dir);
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(config, Json));
    }
}
