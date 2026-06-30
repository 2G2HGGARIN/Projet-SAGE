using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using Sage100.Integration.Core.Sources;
using Sage100_Integration_App.Services;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Sage100_Integration_App.Pages;

/// <summary>Étape 2 : choix du format de source, lecture et aperçu.</summary>
public sealed partial class SourcePage : Page
{
    private WorkflowState State => WorkflowState.Instance;

    public SourcePage()
    {
        InitializeComponent();
    }

    private string SelectedFormat =>
        (FormatCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "excel";

    private void OnFormatChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FilePanel is null || SqlPanel is null) return; // pendant l'init
        bool isSql = SelectedFormat == "sql";
        FilePanel.Visibility = isSql ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;
        SqlPanel.Visibility = isSql ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;
    }

    private async void OnBrowseClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        // Desktop : associer le picker au HWND de la fenêtre principale.
        var hwnd = WindowNative.GetWindowHandle(App.MainWindow);
        InitializeWithWindow.Initialize(picker, hwnd);

        if (SelectedFormat == "excel") picker.FileTypeFilter.Add(".xlsx");
        else { picker.FileTypeFilter.Add(".txt"); picker.FileTypeFilter.Add(".csv"); picker.FileTypeFilter.Add("*"); }

        var file = await picker.PickSingleFileAsync();
        if (file is not null) FilePathBox.Text = file.Path;
    }

    private async void OnReadClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        Busy.IsActive = true;
        ReadButton.IsEnabled = false;
        try
        {
            ISourceReader reader = BuildReader();
            var table = await Task.Run(reader.Read);
            State.Source = table;
            State.SourceDescription = DescribeSource();

            SummaryText.Text = $"{table.Columns.Count} colonnes · {table.Rows.Count} lignes lues.";
            PreviewText.Text = BuildPreview(table);
        }
        catch (Exception ex)
        {
            SummaryText.Text = string.Empty;
            PreviewText.Text = "Erreur de lecture : " + (ex.InnerException?.Message ?? ex.Message);
            State.Source = null;
        }
        finally
        {
            Busy.IsActive = false;
            ReadButton.IsEnabled = true;
        }
    }

    private ISourceReader BuildReader() => SelectedFormat switch
    {
        "excel" => new ExcelSourceReader(RequirePath()),
        "tab" => DelimitedTextSourceReader.Tab(RequirePath()),
        "semicolon" => DelimitedTextSourceReader.Semicolon(RequirePath()),
        "sql" => new SqlSourceReader(
            string.IsNullOrWhiteSpace(SqlConnBox.Text) ? throw new InvalidOperationException("Chaîne de connexion SQL requise.") : SqlConnBox.Text.Trim(),
            BuildSqlQuery()),
        _ => throw new InvalidOperationException("Format non supporté.")
    };

    private string RequirePath() =>
        string.IsNullOrWhiteSpace(FilePathBox.Text)
            ? throw new InvalidOperationException("Sélectionnez un fichier.")
            : FilePathBox.Text.Trim();

    private string BuildSqlQuery()
    {
        var q = SqlQueryBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(q)) throw new InvalidOperationException("Requête ou table SQL requise.");
        // Si l'utilisateur a saisi un simple nom de table/vue, en faire un SELECT *.
        return q.StartsWith("select", StringComparison.OrdinalIgnoreCase) ? q : $"SELECT * FROM {q}";
    }

    private string DescribeSource() => SelectedFormat switch
    {
        "sql" => $"SQL externe : {BuildSqlQuery()}",
        _ => $"{SelectedFormat} : {FilePathBox.Text.Trim()}"
    };

    private static string BuildPreview(SourceTable table)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(" | ", table.Columns));
        sb.AppendLine(new string('-', Math.Min(120, string.Join(" | ", table.Columns).Length)));
        foreach (var row in table.Rows.Take(15))
            sb.AppendLine(string.Join(" | ", table.Columns.Select(c => row[c]?.ToString() ?? "")));
        if (table.Rows.Count > 15)
            sb.AppendLine($"… (+{table.Rows.Count - 15} lignes)");
        return sb.ToString();
    }
}
