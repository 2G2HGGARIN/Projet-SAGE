using System;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Sage100.Integration.Contracts;
using Sage100.Integration.Core.Mapping;
using Sage100_Integration_App.Services;
using Sage100_Integration_App.ViewModels;

namespace Sage100_Integration_App.Pages;

/// <summary>Étape 3 : édition du mapping colonnes ↔ propriétés Sage et aperçu de la requête.</summary>
public sealed partial class MappingPage : Page
{
    private WorkflowState State => WorkflowState.Instance;

    private readonly ObservableCollection<string> _columns = new();
    private readonly ObservableCollection<MappingRowViewModel> _headerRows = new();
    private readonly ObservableCollection<MappingRowViewModel> _lineRows = new();

    public MappingPage()
    {
        InitializeComponent();
        DomainCombo.ItemsSource = Enum.GetValues(typeof(SageDomain));
        DomainCombo.SelectedItem = SageDomain.Article;
        HeaderList.ItemsSource = _headerRows;
        LineList.ItemsSource = _lineRows;
        DocKeyCombo.ItemsSource = _columns;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _columns.Clear();
        if (State.Source is { } src)
        {
            foreach (var c in src.Columns) _columns.Add(c);
            SourceInfo.Text = $"Source : {src.Columns.Count} colonnes · {src.Rows.Count} lignes.";
        }
        else
        {
            SourceInfo.Text = "Aucune source lue — revenez à l'étape « Source ».";
        }
    }

    private SageDomain SelectedDomain =>
        DomainCombo.SelectedItem is SageDomain d ? d : SageDomain.Article;

    private static bool IsDocument(SageDomain d) => d is
        SageDomain.DocumentVente or SageDomain.DocumentAchat or
        SageDomain.DocumentStock or SageDomain.DocumentInterne;

    private void OnDomainChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DocKeyPanel is null || LinePanel is null) return;
        bool doc = IsDocument(SelectedDomain);
        DocKeyPanel.Visibility = doc ? Visibility.Visible : Visibility.Collapsed;
        LinePanel.Visibility = doc ? Visibility.Visible : Visibility.Collapsed;
        HeaderLabel.Text = doc ? "Champs de l'en-tête" : "Champs de l'objet";
    }

    private void OnAddHeaderRow(object sender, RoutedEventArgs e)
        => _headerRows.Add(new MappingRowViewModel(_columns));

    private void OnAddLineRow(object sender, RoutedEventArgs e)
        => _lineRows.Add(new MappingRowViewModel(_columns));

    private void OnAutofill(object sender, RoutedEventArgs e)
    {
        _headerRows.Clear();
        foreach (var col in _columns)
            _headerRows.Add(new MappingRowViewModel(_columns)
            {
                SourceColumn = col,
                SageProperty = col // à ajuster par l'utilisateur vers le nom XX_*
            });
    }

    private void OnBuildClick(object sender, RoutedEventArgs e)
    {
        if (State.Source is null)
        {
            BuildSummary.Text = "Aucune source : lisez d'abord une source à l'étape 2.";
            return;
        }

        var profile = new MappingProfile
        {
            Name = SelectedDomain.ToString(),
            Domain = SelectedDomain,
            DocumentKeyColumn = IsDocument(SelectedDomain) ? DocKeyCombo.SelectedItem as string : null,
            HeaderMappings = _headerRows
                .Where(r => !string.IsNullOrWhiteSpace(r.SageProperty))
                .Select(r => r.ToFieldMapping()).ToList(),
            LineMappings = IsDocument(SelectedDomain)
                ? _lineRows.Where(r => !string.IsNullOrWhiteSpace(r.SageProperty)).Select(r => r.ToFieldMapping()).ToList()
                : new()
        };

        if (profile.HeaderMappings.Count == 0)
        {
            BuildSummary.Text = "Ajoutez au moins un champ mappé.";
            return;
        }

        var outcome = new MappingEngine().Build(State.Source, profile);

        State.MappingProfile = profile;
        State.PreparedRequest = outcome.Request;
        State.MappingIssues = outcome.Issues;

        var valid = outcome.Request.Rows.Count;
        var issues = outcome.Issues.Count;
        var detail = issues == 0
            ? "Aucune anomalie."
            : string.Join("  ·  ", outcome.Issues.Take(3).Select(i => $"L{i.RowNumber}: {i.Message}"))
              + (issues > 3 ? $"  (+{issues - 3})" : "");
        BuildSummary.Text = $"✔ {valid} objet(s) prêt(s) · {issues} ligne(s) rejetée(s). {detail}";
    }
}
