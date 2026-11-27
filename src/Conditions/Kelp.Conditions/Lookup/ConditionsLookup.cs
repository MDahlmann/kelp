using System.Globalization;
using Dapr.Client;
using Kelp.Conditions.RefitInterfaces;

namespace Kelp.Conditions.Lookup;

public class ConditionsLookup
{
    private const string StateStoreName = "statestore";

    // Dapr's per-item TTL. An answer for a past hour rarely changes, so about 15 minutes is plenty.
    private static readonly IReadOnlyDictionary<string, string> CacheMetadata =
        new Dictionary<string, string> { ["ttlInSeconds"] = "900" };

    private readonly IOpenMeteoForecastApi _openMeteo;
    private readonly DaprClient _dapr;

    public ConditionsLookup(IOpenMeteoForecastApi openMeteo, DaprClient dapr)
    {
        _openMeteo = openMeteo;
        _dapr = dapr;
    }

    public async Task<ConditionsResponse> LookupAsync(double latitude, double longitude, DateTimeOffset recordedAt,
        CancellationToken cancellationToken = default)
    {
        var utc = recordedAt.UtcDateTime;
        var hour = new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc);

        // Nearby places share one answer: two decimals is about 1 km, well inside one forecast grid cell.
        var roundedLatitude = RoundCoordinate(latitude);
        var roundedLongitude = RoundCoordinate(longitude);

        var cacheKey = CacheKey(roundedLatitude, roundedLongitude, hour);
        var cached = await _dapr.GetStateAsync<ConditionsResponse?>(StateStoreName, cacheKey, cancellationToken: cancellationToken);
        if (cached != null) return cached;

        var forecast = await GetForecastAsync(roundedLatitude, roundedLongitude, hour, cancellationToken);
        var conditions = ConditionsAt(forecast.Hourly, hour);

        await _dapr.SaveStateAsync(StateStoreName, cacheKey, conditions,
            metadata: CacheMetadata, cancellationToken: cancellationToken);

        return conditions;
    }

    private async Task<OpenMeteoForecastDTO> GetForecastAsync(double latitude, double longitude, DateTime hour,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _openMeteo.GetHourlyForecastAsync(latitude, longitude, hour, hour, cancellationToken);
        }
        // Anything that goes wrong in the call (an HTTP error, a refused connection, the timeout, a body that won't
        // deserialise) means no weather. Only the caller giving up is passed on as it is.
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ConditionsUnavailableException("The weather API call failed.", ex);
        }
    }

    // Picks the slot whose time is the hour, rather than trusting Open-Meteo to return exactly the one asked for.
    private static ConditionsResponse ConditionsAt(OpenMeteoHourlyDTO hourly, DateTime hour)
    {
        var index = hourly.Time.FindIndex(time => ParseUtcHour(time) == hour);
        if (index < 0) throw new ConditionsUnavailableException($"The weather API has no slot for {hour:O}.");

        var temperatureC = hourly.Temperature2m.ElementAtOrDefault(index);
        var windSpeedMs = hourly.WindSpeed10m.ElementAtOrDefault(index);
        var windDirectionDeg = hourly.WindDirection10m.ElementAtOrDefault(index);
        var weatherCode = hourly.WeatherCode.ElementAtOrDefault(index);
        if (temperatureC == null || windSpeedMs == null || windDirectionDeg == null || weatherCode == null)
            throw new ConditionsUnavailableException($"The weather API has no values for {hour:O}.");

        return new ConditionsResponse(
            temperatureC.Value,
            windSpeedMs.Value,
            windDirectionDeg.Value,
            weatherCode.Value,
            new DateTimeOffset(hour));
    }

    // Adding 0.0 turns -0 into 0, so places either side of the equator or the prime meridian share a key.
    private static double RoundCoordinate(double coordinate)
        => Math.Round(coordinate, 2, MidpointRounding.AwayFromZero) + 0.0;

    private static string CacheKey(double latitude, double longitude, DateTime hour)
        => string.Create(CultureInfo.InvariantCulture, $"conditions:{latitude:F2}:{longitude:F2}:{hour:yyyy-MM-ddTHH}");

    private static DateTime ParseUtcHour(string time)
        => DateTime.ParseExact(time, OpenMeteoForecastDTO.HourFormat, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
