using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using PavingServiceManagement.Models;

namespace PavingServiceManagement.Services;

public class WeatherService(HttpClient client, IMemoryCache cache)
{
    // The only request field sent to the geocoder is the ZIP. The weather
    // endpoint then receives the resulting coordinates, never a street address.
    public async Task<Forecast?> GetAsync(string zip, CancellationToken cancellation)
    {
        if (cache.TryGetValue<Forecast>(zip, out var saved)) return saved;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            // Open-Meteo's geocoder turns a US ZIP code into coordinates.
            var search = await client.GetFromJsonAsync<Search>(
                $"https://geocoding-api.open-meteo.com/v1/search?name={zip}&countryCode=US&count=1",
                timeout.Token);
            var place = search?.Results?.FirstOrDefault();
            if (place?.Latitude == null || place.Longitude == null || place.Name == null) return null;

            // Ask for seven local calendar dates, temperatures in Fahrenheit and
            // the highest precipitation probability on each day.
            var coordinates = FormattableString.Invariant($"latitude={place.Latitude}&longitude={place.Longitude}");
            var url = "https://api.open-meteo.com/v1/forecast?" + coordinates
                + "&daily=temperature_2m_max,temperature_2m_min,precipitation_probability_max"
                + "&temperature_unit=fahrenheit&timezone=auto&forecast_days=7";
            var data = await client.GetFromJsonAsync<Response>(url, timeout.Token);
            var daily = data?.Daily;
            if (daily?.Time == null || daily.High == null || daily.Low == null) return null;

            // Each array uses the same index for a given date. A missing chance
            // of precipitation stays unknown instead of being reported as zero.
            var days = new List<ForecastDay>();
            for (int i = 0; i < daily.Time.Length; i++)
            {
                if (!DateOnly.TryParseExact(daily.Time[i], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var day)) continue;
                if (daily.High.ElementAtOrDefault(i) is not double high ||
                    daily.Low.ElementAtOrDefault(i) is not double low) continue;
                days.Add(new ForecastDay(day, low, high, daily.Rain?.ElementAtOrDefault(i)));
            }
            if (days.Count == 0) return null;
            var location = string.IsNullOrEmpty(place.Admin1) ? place.Name : $"{place.Name}, {place.Admin1}";
            var result = new Forecast(location, DateTime.UtcNow, days);
            return cache.Set(zip, result, TimeSpan.FromMinutes(15));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException or NotSupportedException)
        {
            // A network outage or unexpected response must not block job updates.
            return null;
        }
    }

    // These small types match just the fields the app reads from the JSON.
    private record Search(Place[]? Results);
    private record Place(string? Name, string? Admin1, double? Latitude, double? Longitude);
    private record Response(DailyValues? Daily);
    private record DailyValues(string[]? Time,
        [property: JsonPropertyName("temperature_2m_max")] double?[]? High,
        [property: JsonPropertyName("temperature_2m_min")] double?[]? Low,
        [property: JsonPropertyName("precipitation_probability_max")] int?[]? Rain);
}
