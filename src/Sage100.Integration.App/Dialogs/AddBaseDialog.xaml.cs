using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using Sage100.Integration.Data.Entities;
using Sage100.Integration.ObjetsMetiers;
using Sage100_Integration_App.Services;

namespace Sage100_Integration_App.Dialogs;

/// <summary>
/// Fenêtre modale d'ajout d'une base au registre. Valide la saisie, tente de lire la
/// raison sociale (P_DOSSIER.D_RaisonSoc) en SQL, puis enregistre (avec contrôle d'unicité).
/// </summary>
public sealed partial class AddBaseDialog : ContentDialog
{
    /// <summary>Base ajoutée (renseignée après enregistrement réussi).</summary>
    public SageBase? Added { get; private set; }

    public AddBaseDialog()
    {
        InitializeComponent();
    }

    private async void OnPrimaryClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        // Empêche la fermeture tant que l'enregistrement n'a pas réussi.
        var deferral = args.GetDeferral();
        try
        {
            if (string.IsNullOrWhiteSpace(LabelBox.Text) || string.IsNullOrWhiteSpace(ComptableBox.Text))
            {
                ShowError("Le libellé et la base comptable sont obligatoires.");
                args.Cancel = true;
                return;
            }

            var registry = AppSession.Instance.Registry;
            if (registry is null)
            {
                ShowError("Registre indisponible.");
                args.Cancel = true;
                return;
            }

            Busy.IsActive = true;

            var entity = new SageBase
            {
                Label = LabelBox.Text.Trim(),
                ComptableName = ComptableBox.Text.Trim(),
                CommercialeName = Empty(CommercialeBox.Text),
                CompanyServer = Empty(ServerBox.Text),
                CompanyDatabaseName = Empty(DatabaseBox.Text),
                SageUser = Empty(UserBox.Text),
                SagePassword = string.IsNullOrEmpty(PwdBox.Password) ? null : PwdBox.Password,
                RaisonSociale = await TryReadRaisonSocialeAsync(ServerBox.Text.Trim(), DatabaseBox.Text.Trim())
            };

            var userName = AppSession.Instance.CurrentUser?.UserName ?? "système";
            Added = await registry.AddBaseAsync(entity, userName);
        }
        catch (Exception ex)
        {
            ShowError(ex.InnerException?.Message ?? ex.Message);
            args.Cancel = true;
        }
        finally
        {
            Busy.IsActive = false;
            deferral.Complete();
        }
    }

    private static string? Empty(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>Lit la raison sociale en SQL si serveur+base fournis ; ne bloque jamais l'ajout.</summary>
    private static async Task<string?> TryReadRaisonSocialeAsync(string server, string database)
    {
        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(database))
            return null;
        try
        {
            var reader = new SageSqlReader(SageSqlReader.BuildConnectionString(server, database));
            var value = await reader.ScalarAsync("SELECT TOP 1 D_RaisonSoc FROM P_DOSSIER");
            return value?.ToString();
        }
        catch
        {
            return null; // raison sociale non lue : non bloquant
        }
    }

    private void ShowError(string message)
    {
        ErrorBar.Message = message;
        ErrorBar.IsOpen = true;
    }
}
