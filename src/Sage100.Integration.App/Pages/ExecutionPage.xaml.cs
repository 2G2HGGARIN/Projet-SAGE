using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Sage100.Integration.Contracts;
using Sage100_Integration_App.Services;
using Sage100_Integration_App.ViewModels;

namespace Sage100_Integration_App.Pages;

/// <summary>Étape 4 : options d'exécution, lancement de l'import et rapport ligne par ligne.</summary>
public sealed partial class ExecutionPage : Page
{
    private WorkflowState State => WorkflowState.Instance;

    public ExecutionPage()
    {
        InitializeComponent();
    }

    private async void OnRunClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (!State.IsConnected)
        {
            ShowSummary(InfoBarSeverity.Warning, "Non connecté : ouvrez d'abord la base (étape 1).");
            return;
        }
        if (State.PreparedRequest is null || State.PreparedRequest.Rows.Count == 0)
        {
            ShowSummary(InfoBarSeverity.Warning, "Aucune requête préparée : validez le mapping (étape 3).");
            return;
        }

        var request = State.PreparedRequest;
        request.Options = new ImportOptions
        {
            DryRun = DryRunCheck.IsChecked == true,
            UpdateExisting = UpdateCheck.IsChecked == true,
            StopOnFirstError = StopCheck.IsChecked == true
        };

        Busy.IsActive = true;
        RunButton.IsEnabled = false;
        try
        {
            var result = await State.Service.ImportAsync(request);
            State.LastResult = result;
            ReportList.ItemsSource = BuildReport(result);

            var severity = result.FailureCount == 0 ? InfoBarSeverity.Success
                : result.SuccessCount == 0 ? InfoBarSeverity.Error
                : InfoBarSeverity.Warning;
            var mode = request.Options.DryRun ? " (contrôle à blanc)" : "";
            ShowSummary(severity, $"{result.SuccessCount} succès · {result.FailureCount} échec(s){mode}.");
        }
        catch (Exception ex)
        {
            ShowSummary(InfoBarSeverity.Error, "Erreur d'exécution : " + (ex.InnerException?.Message ?? ex.Message));
        }
        finally
        {
            Busy.IsActive = false;
            RunButton.IsEnabled = true;
        }
    }

    private static List<ReportLine> BuildReport(ImportResult result) =>
        result.Rows.Select(r => new ReportLine
        {
            RowNumber = r.RowNumber.ToString(),
            Glyph = r.Success ? "✔" : "✖",
            Identifier = r.Identifier ?? string.Empty,
            Message = r.Success ? "OK" : string.Join(" ; ", r.Errors)
        }).ToList();

    private void ShowSummary(InfoBarSeverity severity, string message)
    {
        SummaryBar.Severity = severity;
        SummaryBar.Message = message;
        SummaryBar.IsOpen = true;
    }
}
