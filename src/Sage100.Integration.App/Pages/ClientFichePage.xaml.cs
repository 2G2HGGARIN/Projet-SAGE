using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Sage100.Integration.Contracts;
using Sage100_Integration_App.Services;
using Windows.System;

namespace Sage100_Integration_App.Pages;

/// <summary>
/// Fiche client : coordonnées (F_COMPTET), carte Waze (embed iframe) et bouton itinéraire
/// (deeplink Waze). La carte nécessite des coordonnées obtenues par géocodage de l'adresse.
/// </summary>
public sealed partial class ClientFichePage : Page
{
    private SageClient? _client;
    private GeoPoint? _geo;

    public ClientFichePage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _client = e.Parameter as SageClient;
        if (_client is null) return;

        TitleText.Text = _client.Intitule;
        NumeroText.Text = _client.Numero;
        AdresseText.Text = Or(_client.Adresse);
        ComplementText.Text = Or(_client.Complement);
        CpText.Text = Or(_client.CodePostal);
        VilleText.Text = Or(_client.Ville);
        PaysText.Text = Or(_client.Pays);
        SiretText.Text = Or(_client.Siret);
        ApeText.Text = Or(_client.Ape);
        TvaText.Text = Or(_client.IdentifiantTva);

        await LoadMapAsync(_client.AdresseComplete);
    }

    private async System.Threading.Tasks.Task LoadMapAsync(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            ShowMapPlaceholder("Aucune adresse renseignée pour ce client.");
            return;
        }

        _geo = await Geocoder.GeocodeAsync(address);
        if (_geo is null)
        {
            ShowMapPlaceholder("Adresse non localisable automatiquement. Le bouton « Itinéraire » reste utilisable (recherche par adresse).");
            return;
        }

        try
        {
            await MapView.EnsureCoreWebView2Async();
            var p = _geo.Value;
            var src = $"https://embed.waze.com/iframe?zoom=15&lat={p.LatInvariant}&lon={p.LonInvariant}&pin=1";
            // iFrame responsive (reco Waze) : le conteneur remplit le viewport, l'iFrame le
            // remplit à 100 % — la carte se redimensionne automatiquement avec la fenêtre.
            var html =
                "<!DOCTYPE html><html><head>" +
                "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">" +
                "<style>*{box-sizing:border-box}html,body{height:100%;margin:0;padding:0;overflow:hidden}" +
                ".map{position:absolute;inset:0}.map iframe{width:100%;height:100%;border:0;display:block}</style>" +
                "</head><body><div class=\"map\">" +
                $"<iframe src=\"{src}\" allowfullscreen></iframe>" +
                "</div></body></html>";
            MapView.NavigateToString(html);
        }
        catch (Exception ex)
        {
            ShowMapPlaceholder("Carte indisponible : " + ex.Message);
        }
    }

    private void ShowMapPlaceholder(string message)
    {
        MapView.Visibility = Visibility.Collapsed;
        MapPlaceholder.Text = message;
        MapPlaceholder.Visibility = Visibility.Visible;
    }

    private async void OnItineraireClick(object sender, RoutedEventArgs e)
    {
        if (_client is null) return;

        // Deeplink Waze : par coordonnées si disponibles, sinon par adresse (recherche).
        string url = _geo is { } p
            ? $"https://www.waze.com/ul?ll={p.LatInvariant}%2C{p.LonInvariant}&navigate=yes"
            : $"https://www.waze.com/ul?q={Uri.EscapeDataString(_client.AdresseComplete)}&navigate=yes";

        await Launcher.LaunchUriAsync(new Uri(url));
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        if (Frame.CanGoBack) Frame.GoBack();
    }

    private static string Or(string? value) => string.IsNullOrWhiteSpace(value) ? "—" : value!;
}
