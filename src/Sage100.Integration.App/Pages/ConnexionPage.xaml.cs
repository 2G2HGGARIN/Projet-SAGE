using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Sage100.Integration.Contracts;
using Sage100.Integration.Data.Entities;
using Sage100_Integration_App.Dialogs;
using Sage100_Integration_App.Services;

namespace Sage100_Integration_App.Pages;

/// <summary>Étape 1 : registre des bases Sage (liste, ajout, suppression) et ouverture.</summary>
public sealed partial class ConnexionPage : Page
{
    private WorkflowState State => WorkflowState.Instance;

    public ConnexionPage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        var registry = AppSession.Instance.Registry;
        if (registry is null) return;
        try
        {
            BasesList.ItemsSource = await registry.GetBasesAsync();
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, "Lecture du registre impossible : " + (ex.InnerException?.Message ?? ex.Message));
        }
    }

    private async void OnAddClick(object sender, RoutedEventArgs e)
    {
        var dialog = new AddBaseDialog { XamlRoot = XamlRoot };
        await dialog.ShowAsync();
        if (dialog.Added is not null)
        {
            await ReloadAsync();
            ShowStatus(InfoBarSeverity.Success, $"Base « {dialog.Added.Label} » ajoutée.");
        }
    }

    private async void OnRefreshClick(object sender, RoutedEventArgs e) => await ReloadAsync();

    private SageBase? Selected => BasesList.SelectedItem as SageBase;

    private async void OnOpenClick(object sender, RoutedEventArgs e)
    {
        var b = Selected;
        if (b is null) { ShowStatus(InfoBarSeverity.Warning, "Sélectionnez une base."); return; }

        State.Connection = new SageConnectionInfo
        {
            ComptableName = b.ComptableName,
            CommercialeName = b.CommercialeName,
            CompanyServer = b.CompanyServer,
            CompanyDatabaseName = b.CompanyDatabaseName,
            UserName = b.SageUser ?? string.Empty,
            UserPassword = b.SagePassword ?? string.Empty
        };

        await RunBusyAsync(async () =>
        {
            var result = await State.Service.OpenAsync(State.Connection);
            State.IsConnected = result.Success;
            ShowStatus(result.Success ? InfoBarSeverity.Success : InfoBarSeverity.Error,
                result.Message ?? (result.Success ? "Base ouverte." : "Échec d'ouverture."));
        });
    }

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        var b = Selected;
        if (b is null) { ShowStatus(InfoBarSeverity.Warning, "Sélectionnez une base."); return; }

        var confirm = new ContentDialog
        {
            Title = "Supprimer la base",
            Content = $"Confirmer la suppression de « {b.Label} » du registre ? (La base Sage elle-même n'est pas affectée.)",
            PrimaryButtonText = "Supprimer",
            CloseButtonText = "Annuler",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary) return;

        await RunBusyAsync(async () =>
        {
            var user = AppSession.Instance.CurrentUser?.UserName ?? "système";
            await AppSession.Instance.Registry!.DeleteBaseAsync(b.Id, user);
            await ReloadAsync();
            ShowStatus(InfoBarSeverity.Informational, $"Base « {b.Label} » supprimée du registre.");
        });
    }

    private async void OnPingClick(object sender, RoutedEventArgs e)
        => await RunBusyAsync(async () =>
        {
            var info = await State.Service.PingAsync();
            ShowStatus(InfoBarSeverity.Informational, info);
        });

    private async void OnCloseClick(object sender, RoutedEventArgs e)
        => await RunBusyAsync(async () =>
        {
            await State.Service.CloseAsync();
            State.IsConnected = false;
            ShowStatus(InfoBarSeverity.Informational, "Base fermée.");
        });

    private async Task RunBusyAsync(Func<Task> action)
    {
        Busy.IsActive = true;
        try { await action(); }
        catch (Exception ex) { ShowStatus(InfoBarSeverity.Error, ex.InnerException?.Message ?? ex.Message); }
        finally { Busy.IsActive = false; }
    }

    private void ShowStatus(InfoBarSeverity severity, string message)
    {
        StatusBar.Severity = severity;
        StatusBar.Message = message;
        StatusBar.IsOpen = true;
    }
}
