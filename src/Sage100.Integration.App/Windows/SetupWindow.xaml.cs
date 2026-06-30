using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Sage100.Integration.Data.Deployment;
using Sage100_Integration_App.Services;

namespace Sage100_Integration_App.Windows;

/// <summary>Assistant de premier lancement : choix du mode, création de la base, compte SUPERADMIN.</summary>
public sealed partial class SetupWindow : Window
{
    public SetupWindow()
    {
        InitializeComponent();
    }

    private void OnModeChanged(object sender, RoutedEventArgs e)
    {
        if (CentralPanel is null) return;
        CentralPanel.Visibility = CentralRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnAuthChanged(object sender, RoutedEventArgs e)
    {
        if (SqlLoginPanel is null) return;
        SqlLoginPanel.Visibility = IntegratedCheck.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void OnCreateClick(object sender, RoutedEventArgs e)
    {
        if (!Validate(out var error))
        {
            Show(InfoBarSeverity.Warning, error);
            return;
        }

        var config = new DeploymentConfig
        {
            Mode = CentralRadio.IsChecked == true ? DeploymentMode.Centralized : DeploymentMode.Local,
            Server = CentralRadio.IsChecked == true ? ServerBox.Text.Trim() : null,
            IntegratedSecurity = IntegratedCheck.IsChecked == true,
            SqlUser = IntegratedCheck.IsChecked == true ? null : SqlUserBox.Text.Trim(),
            SqlPassword = IntegratedCheck.IsChecked == true ? null : SqlPwdBox.Password
        };

        Busy.IsActive = true;
        CreateButton.IsEnabled = false;
        try
        {
            var session = AppSession.Instance;
            session.UseConfig(config);
            await session.Identity!.InitializeAsync(SuperUserBox.Text.Trim(), SuperPwdBox.Password);
            session.ConfigStore.Save(config);

            Show(InfoBarSeverity.Success, "Base créée. Redirection vers la connexion…");
            App.SwitchWindow(new LoginWindow());
        }
        catch (Exception ex)
        {
            Show(InfoBarSeverity.Error, "Échec de création : " + (ex.InnerException?.Message ?? ex.Message));
        }
        finally
        {
            Busy.IsActive = false;
            CreateButton.IsEnabled = true;
        }
    }

    private bool Validate(out string error)
    {
        error = string.Empty;
        if (CentralRadio.IsChecked == true && string.IsNullOrWhiteSpace(ServerBox.Text))
        { error = "Renseignez l'instance SQL (serveur\\instance)."; return false; }
        if (CentralRadio.IsChecked == true && IntegratedCheck.IsChecked == false
            && string.IsNullOrWhiteSpace(SqlUserBox.Text))
        { error = "Renseignez le login SQL."; return false; }
        if (string.IsNullOrWhiteSpace(SuperUserBox.Text))
        { error = "Renseignez l'identifiant SUPERADMIN."; return false; }
        if (SuperPwdBox.Password.Length < 6)
        { error = "Le mot de passe SUPERADMIN doit faire au moins 6 caractères."; return false; }
        if (SuperPwdBox.Password != SuperPwdConfirmBox.Password)
        { error = "La confirmation du mot de passe ne correspond pas."; return false; }
        return true;
    }

    private void Show(InfoBarSeverity severity, string message)
    {
        StatusBar.Severity = severity;
        StatusBar.Message = message;
        StatusBar.IsOpen = true;
    }
}
