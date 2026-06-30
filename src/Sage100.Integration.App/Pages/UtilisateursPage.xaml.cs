using System;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Sage100_Integration_App.Services;
using Sage100_Integration_App.ViewModels;

namespace Sage100_Integration_App.Pages;

/// <summary>Écran « Utilisateurs » (P3.0 : liste en lecture seule des comptes).</summary>
public sealed partial class UtilisateursPage : Page
{
    public UtilisateursPage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        var identity = AppSession.Instance.Identity;
        if (identity is null) return;

        try
        {
            var users = await identity.GetUsersAsync();
            UsersList.ItemsSource = users.Select(u => new UserRow
            {
                UserName = u.UserName,
                DisplayName = u.DisplayName,
                Role = u.Role.ToString(),
                Status = u.IsActive ? (u.MustChangePassword ? "Actif (mdp à changer)" : "Actif") : "Inactif"
            }).ToList();
        }
        catch (Exception ex)
        {
            UsersList.ItemsSource = new[]
            {
                new UserRow { UserName = "—", DisplayName = "Erreur de lecture : " + (ex.InnerException?.Message ?? ex.Message) }
            };
        }
    }
}
