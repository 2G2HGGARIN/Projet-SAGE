using Microsoft.UI.Xaml;
using Sage100_Integration_App.Services;
using Sage100_Integration_App.Windows;

// Démarrage : 1er lancement → assistant de configuration ; sinon → connexion ; puis main screen.

namespace Sage100_Integration_App;

/// <summary>
/// Comportement applicatif. Aiguille au démarrage entre l'assistant de premier lancement
/// (base applicative non configurée), l'écran de connexion, et l'écran principal.
/// </summary>
public partial class App : Application
{
    /// <summary>Fenêtre active courante, exposée pour l'initialisation des pickers (HWND).</summary>
    public static Window? MainWindow { get; set; }

    public App()
    {
        InitializeComponent();
        // Filet de sécurité : évite qu'une exception non interceptée ferme brutalement
        // l'application ; on la neutralise et on la trace (diagnostic).
        UnhandledException += (_, e) =>
        {
            System.Diagnostics.Debug.WriteLine("[UnhandledException] " + e.Message);
            e.Handled = true;
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var session = AppSession.Instance;

        Window startup;
        if (!session.ConfigStore.IsConfigured)
        {
            startup = new SetupWindow();
        }
        else
        {
            session.UseConfig(session.ConfigStore.Load()!);
            startup = new LoginWindow();
        }

        MainWindow = startup;
        startup.Activate();
    }

    /// <summary>Remplace la fenêtre active (transitions setup → login → main).</summary>
    public static void SwitchWindow(Window next)
    {
        var previous = MainWindow;
        MainWindow = next;
        next.Activate();
        previous?.Close();
    }
}
