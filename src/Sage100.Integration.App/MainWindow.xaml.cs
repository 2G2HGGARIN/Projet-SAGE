using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Sage100_Integration_App.Pages;
using Sage100_Integration_App.Services;
using Sage100_Integration_App.Windows;

// Écran principal : panneau gauche (Import + Administration) et compte connecté.

namespace Sage100_Integration_App;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.SetIcon("Assets/AppIcon.ico");

        var user = AppSession.Instance.CurrentUser;
        UserText.Text = user?.DisplayName ?? user?.UserName ?? string.Empty;
        RoleText.Text = user?.Role.ToString() ?? string.Empty;

        // Sous-rubriques de documentation réservées au SUPERADMIN.
        var superAdmin = AppSession.Instance.IsSuperAdmin;
        DocReferentielItem.Visibility = superAdmin ? Visibility.Visible : Visibility.Collapsed;
        DocDeploiementItem.Visibility = superAdmin ? Visibility.Visible : Visibility.Collapsed;
        DocMigrationItem.Visibility = superAdmin ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnLogoutClick(object sender, RoutedEventArgs e)
    {
        AppSession.Instance.CurrentUser = null;
        App.SwitchWindow(new LoginWindow());
    }

    private void TitleBar_PaneToggleRequested(TitleBar sender, object args)
    {
        NavView.IsPaneOpen = !NavView.IsPaneOpen;
    }

    private void TitleBar_BackRequested(TitleBar sender, object args)
    {
        NavFrame.GoBack();
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem item)
        {
            switch (item.Tag)
            {
                case "connexion":
                    NavFrame.Navigate(typeof(ConnexionPage));
                    break;
                case "source":
                    NavFrame.Navigate(typeof(SourcePage));
                    break;
                case "mapping":
                    NavFrame.Navigate(typeof(MappingPage));
                    break;
                case "execution":
                    NavFrame.Navigate(typeof(ExecutionPage));
                    break;
                case "parametres":
                    NavFrame.Navigate(typeof(ParametresPage));
                    break;
                case "utilisateurs":
                    NavFrame.Navigate(typeof(UtilisateursPage));
                    break;
                case "documentations":
                case "doc-guide":
                    NavFrame.Navigate(typeof(DocumentationsPage));
                    break;
                case "doc-referentiel":
                    NavFrame.Navigate(typeof(ReferentielPage));
                    break;
                case "doc-deploiement":
                    NavFrame.Navigate(typeof(DeploiementPage));
                    break;
                case "doc-migration":
                    NavFrame.Navigate(typeof(MigrationPage));
                    break;
                case "clients":
                case "clients-liste":
                    NavFrame.Navigate(typeof(ClientsListPage));
                    break;
                case null:
                    break; // en-tête/parent sans cible : simple expansion
                default:
                    throw new InvalidOperationException($"Onglet inconnu : {item.Tag}");
            }
        }
    }
}
