using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Sage100_Integration_App.Services;

/// <summary>Coordonnées géographiques (latitude/longitude).</summary>
public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    public string LatInvariant => Latitude.ToString(CultureInfo.InvariantCulture);
    public string LonInvariant => Longitude.ToString(CultureInfo.InvariantCulture);
}

/// <summary>
/// Géocodage d'une adresse en latitude/longitude via le service public OpenStreetMap
/// Nominatim (sans clé). Sert à alimenter la carte Waze (qui s'embarque par lat/lon).
/// Best-effort : renvoie null en cas d'échec (réseau, adresse introuvable).
/// </summary>
public static class Geocoder
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        // Nominatim exige un User-Agent identifiant l'application.
        client.DefaultRequestHeaders.Add("User-Agent", "Sage100.Integration/1.0");
        return client;
    }

    public static async Task<GeoPoint?> GeocodeAsync(string address)
    {
        if (string.IsNullOrWhiteSpace(address)) return null;
        try
        {
            var url = "https://nominatim.openstreetmap.org/search?format=json&limit=1&q="
                      + Uri.EscapeDataString(address);
            var json = await Http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
                return null;
            var first = doc.RootElement[0];
            var lat = double.Parse(first.GetProperty("lat").GetString()!, CultureInfo.InvariantCulture);
            var lon = double.Parse(first.GetProperty("lon").GetString()!, CultureInfo.InvariantCulture);
            return new GeoPoint(lat, lon);
        }
        catch
        {
            return null;
        }
    }
}
