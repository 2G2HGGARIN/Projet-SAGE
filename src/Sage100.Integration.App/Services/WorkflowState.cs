using Sage100.Integration.Contracts;
using Sage100.Integration.Core.Mapping;
using Sage100.Integration.Core.Sources;
using Sage100.Integration.ObjetsMetiers;

namespace Sage100_Integration_App.Services;

/// <summary>
/// État partagé du flux d'import entre les pages (connexion → source → mapping →
/// exécution). Singleton simple : l'application est mono-fenêtre et le flux est
/// séquentiel. Centralise le service d'intégration (in-process) et les artefacts
/// intermédiaires.
/// </summary>
public sealed class WorkflowState
{
    public static WorkflowState Instance { get; } = new();

    private WorkflowState() { }

    /// <summary>
    /// Service d'intégration Sage exécuté en process (x86). Héberge les Objets Métiers
    /// sur un thread STA dédié. L'écriture passe par les Objets Métiers ; la lecture
    /// peut emprunter <see cref="SageSqlReader"/>.
    /// </summary>
    public ISageImportService Service { get; } = new SageImportService();

    /// <summary>Paramètres de connexion saisis.</summary>
    public SageConnectionInfo Connection { get; set; } = new();

    /// <summary>Vrai une fois la base ouverte.</summary>
    public bool IsConnected { get; set; }

    /// <summary>Source lue et normalisée (étape « Source »).</summary>
    public SourceTable? Source { get; set; }

    /// <summary>Description de la source choisie (pour l'affichage).</summary>
    public string? SourceDescription { get; set; }

    /// <summary>Profil de mapping en cours d'édition (étape « Mapping »).</summary>
    public MappingProfile MappingProfile { get; set; } = new();

    /// <summary>Requête d'import prête (issue du mapping validé).</summary>
    public ImportRequest? PreparedRequest { get; set; }

    /// <summary>Anomalies de mapping (lignes rejetées avant écriture).</summary>
    public System.Collections.Generic.List<MappingIssue> MappingIssues { get; set; } = new();

    /// <summary>Dernier résultat d'import (étape « Exécution »).</summary>
    public ImportResult? LastResult { get; set; }
}
