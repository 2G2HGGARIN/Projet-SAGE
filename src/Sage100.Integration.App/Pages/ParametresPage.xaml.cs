using Microsoft.UI.Xaml.Controls;
using Sage100.Integration.Data.Deployment;
using Sage100_Integration_App.Services;

namespace Sage100_Integration_App.Pages;

/// <summary>Écran « Paramètres » (P3.0 : affiche le mode de déploiement ; le reste arrive en P3.1+).</summary>
public sealed partial class ParametresPage : Page
{
    public ParametresPage()
    {
        InitializeComponent();

        var config = AppSession.Instance.Config;
        if (config is null) return;

        DeployModeText.Text = config.Mode == DeploymentMode.Local
            ? "Mode : Local (autonome) — un journal par utilisateur."
            : "Mode : Centralisé — base partagée, audit consolidé.";
        var target = config.Mode == DeploymentMode.Local
            ? DeploymentConfig.LocalDbInstance
            : config.Server ?? "(non défini)";
        DeployTargetText.Text = $"Cible : {target} · base « {config.Database} ».";
    }
}
