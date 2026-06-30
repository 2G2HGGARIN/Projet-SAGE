using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Sage100_Integration_App.Services;

namespace Sage100_Integration_App.Windows;

/// <summary>Écran de connexion. Authentifie via la base applicative et ouvre l'écran principal.</summary>
public sealed partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private void OnPwdKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (e.Key == global::Windows.System.VirtualKey.Enter) OnLoginClick(sender, e);
    }

    private async void OnLoginClick(object sender, RoutedEventArgs e)
    {
        var session = AppSession.Instance;
        if (session.Identity is null)
        {
            Show(InfoBarSeverity.Error, "Configuration absente. Relancez l'application.");
            return;
        }
        if (string.IsNullOrWhiteSpace(UserBox.Text) || PwdBox.Password.Length == 0)
        {
            Show(InfoBarSeverity.Warning, "Saisissez identifiant et mot de passe.");
            return;
        }

        Busy.IsActive = true;
        LoginButton.IsEnabled = false;
        try
        {
            var user = await session.Identity.AuthenticateAsync(UserBox.Text.Trim(), PwdBox.Password);
            if (user is null)
            {
                Show(InfoBarSeverity.Error, "Identifiants invalides ou compte inactif.");
                return;
            }

            if (user.MustChangePassword)
            {
                var changed = await PromptChangePasswordAsync(user.Id);
                if (!changed)
                {
                    Show(InfoBarSeverity.Warning, "Changement de mot de passe requis pour continuer.");
                    return;
                }
            }

            // Applique les migrations en attente (ex. tables ajoutées par une nouvelle version)
            // avant d'entrer dans l'application, pour éviter tout schéma obsolète.
            await session.Identity.EnsureDatabaseAsync();

            session.CurrentUser = user;
            App.SwitchWindow(new MainWindow());
        }
        catch (Exception ex)
        {
            Show(InfoBarSeverity.Error, "Erreur de connexion : " + (ex.InnerException?.Message ?? ex.Message));
        }
        finally
        {
            Busy.IsActive = false;
            LoginButton.IsEnabled = true;
        }
    }

    private async Task<bool> PromptChangePasswordAsync(int userId)
    {
        var newBox = new PasswordBox { Header = "Nouveau mot de passe" };
        var confirmBox = new PasswordBox { Header = "Confirmer", Margin = new Thickness(0, 8, 0, 0) };
        var panel = new StackPanel();
        panel.Children.Add(newBox);
        panel.Children.Add(confirmBox);

        var dialog = new ContentDialog
        {
            Title = "Changement de mot de passe obligatoire",
            Content = panel,
            PrimaryButtonText = "Valider",
            CloseButtonText = "Annuler",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = Content.XamlRoot
        };

        while (true)
        {
            var result = await dialog.ShowAsync();
            if (result != ContentDialogResult.Primary) return false;
            if (newBox.Password.Length < 6 || newBox.Password != confirmBox.Password)
            {
                dialog.Title = "Mot de passe invalide (≥ 6 car. et identique)";
                continue;
            }
            await AppSession.Instance.Identity!.ChangePasswordAsync(userId, newBox.Password);
            return true;
        }
    }

    private void Show(InfoBarSeverity severity, string message)
    {
        StatusBar.Severity = severity;
        StatusBar.Message = message;
        StatusBar.IsOpen = true;
    }
}
