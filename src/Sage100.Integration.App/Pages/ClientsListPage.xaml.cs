using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Sage100.Integration.Contracts;
using Sage100.Integration.Data.Entities;
using Sage100.Integration.ObjetsMetiers;
using Sage100_Integration_App.Services;

namespace Sage100_Integration_App.Pages;

/// <summary>Liste des clients (F_COMPTET) d'une base, en vue liste ou cartes ; clic → fiche.</summary>
public sealed partial class ClientsListPage : Page
{
    public ClientsListPage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        try
        {
            var registry = AppSession.Instance.Registry;
            if (registry is null) return;

            // Seules les bases avec serveur + base SQL renseignés sont interrogeables en lecture.
            var bases = (await registry.GetBasesAsync())
                .Where(b => !string.IsNullOrWhiteSpace(b.CompanyServer) && !string.IsNullOrWhiteSpace(b.CompanyDatabaseName))
                .ToList();
            BaseCombo.ItemsSource = bases;
            if (bases.Count == 0)
                ShowStatus(InfoBarSeverity.Informational, "Aucune base avec serveur/base SQL renseignés. Ajoutez-en une depuis Import › Connexion.");
            else
                BaseCombo.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, "Initialisation impossible : " + (ex.InnerException?.Message ?? ex.Message));
        }
    }

    private async void OnBaseChanged(object sender, SelectionChangedEventArgs e) => await LoadClientsAsync();

    private void OnViewChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListViewMode is null || CardViewMode is null) return;
        bool cards = ViewCombo.SelectedIndex == 1;
        ListViewMode.Visibility = cards ? Visibility.Collapsed : Visibility.Visible;
        CardViewMode.Visibility = cards ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task LoadClientsAsync()
    {
        if (BaseCombo.SelectedItem is not SageBase b) return;
        StatusBar.IsOpen = false;
        Busy.IsActive = true;
        try
        {
            var reader = SageClientReader.ForBase(b.CompanyServer!, b.CompanyDatabaseName!);
            var clients = await reader.GetClientsAsync();
            ListViewMode.ItemsSource = clients;
            CardViewMode.ItemsSource = clients;
            CountText.Text = $"{clients.Count} client(s)";
        }
        catch (Exception ex)
        {
            ListViewMode.ItemsSource = null;
            CardViewMode.ItemsSource = null;
            CountText.Text = string.Empty;
            ShowStatus(InfoBarSeverity.Error, "Lecture des clients impossible : " + (ex.InnerException?.Message ?? ex.Message));
        }
        finally
        {
            Busy.IsActive = false;
        }
    }

    private void OnClientClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is SageClient client)
            Frame.Navigate(typeof(ClientFichePage), client);
    }

    private void ShowStatus(InfoBarSeverity severity, string message)
    {
        StatusBar.Severity = severity;
        StatusBar.Message = message;
        StatusBar.IsOpen = true;
    }
}
