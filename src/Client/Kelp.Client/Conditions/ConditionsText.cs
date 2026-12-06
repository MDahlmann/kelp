using System.Globalization;
using CatchConditions = Kelp.Catches.Contracts.Models.CatchModels.ConditionsResponse;
using FeedConditions = Kelp.Feed.Contracts.Models.FeedModels.ConditionsResponse;
using TripConditions = Kelp.Trips.Contracts.Models.TripModels.ConditionsResponse;

namespace Kelp.Client.Conditions;

/// <summary>
/// How Conditions read, the same on Trip Detail and in the Feed: "Overcast · 11.4 °C · wind 4.2 m/s SW", or a neutral
/// dash when there are none.
/// </summary>
public static class ConditionsText
{
    /// <summary>What shows when a Trip or Catch has no Conditions, whether not captured yet or never.</summary>
    public const string Missing = "—";

    private static readonly string[] CompassPoints = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    // Open-Meteo's table of the WMO weather codes it uses.
    private static readonly Dictionary<int, string> WeatherCodes = new()
    {
        [0] = "Clear sky",
        [1] = "Mainly clear",
        [2] = "Partly cloudy",
        [3] = "Overcast",
        [45] = "Fog",
        [48] = "Depositing rime fog",
        [51] = "Light drizzle",
        [53] = "Moderate drizzle",
        [55] = "Dense drizzle",
        [56] = "Light freezing drizzle",
        [57] = "Dense freezing drizzle",
        [61] = "Slight rain",
        [63] = "Moderate rain",
        [65] = "Heavy rain",
        [66] = "Light freezing rain",
        [67] = "Heavy freezing rain",
        [71] = "Slight snowfall",
        [73] = "Moderate snowfall",
        [75] = "Heavy snowfall",
        [77] = "Snow grains",
        [80] = "Slight rain showers",
        [81] = "Moderate rain showers",
        [82] = "Violent rain showers",
        [85] = "Slight snow showers",
        [86] = "Heavy snow showers",
        [95] = "Thunderstorm",
        [96] = "Thunderstorm with slight hail",
        [99] = "Thunderstorm with heavy hail",
    };

    /// <summary>The nearest of the eight compass points to a direction in degrees, where 0 and 360 are north.</summary>
    public static string CompassPoint(int degrees)
    {
        var normalized = ((degrees % 360) + 360) % 360;
        return CompassPoints[(int)Math.Round(normalized / 45.0, MidpointRounding.AwayFromZero) % CompassPoints.Length];
    }

    /// <summary>A WMO weather code as text, such as "Overcast" for 3.</summary>
    public static string Weather(int weatherCode)
        => WeatherCodes.TryGetValue(weatherCode, out var text) ? text : "Unknown weather";

    /// <summary>A Trip's Conditions as one line, or <see cref="Missing"/> when it has none.</summary>
    public static string Format(TripConditions? conditions)
        => conditions is null
            ? Missing
            : Format(conditions.TemperatureC, conditions.WindSpeedMs, conditions.WindDirectionDeg, conditions.WeatherCode);

    /// <summary>A Catch's Conditions as one line, or <see cref="Missing"/> when it has none.</summary>
    public static string Format(CatchConditions? conditions)
        => conditions is null
            ? Missing
            : Format(conditions.TemperatureC, conditions.WindSpeedMs, conditions.WindDirectionDeg, conditions.WeatherCode);

    /// <summary>A Feed entry's Conditions as one line, or <see cref="Missing"/> when it has none.</summary>
    public static string Format(FeedConditions? conditions)
        => conditions is null
            ? Missing
            : Format(conditions.TemperatureC, conditions.WindSpeedMs, conditions.WindDirectionDeg, conditions.WeatherCode);

    // Invariant culture, so a temperature reads "11.4 °C" whatever the browser's locale.
    private static string Format(double temperatureC, double windSpeedMs, int windDirectionDeg, int weatherCode)
        => string.Create(CultureInfo.InvariantCulture,
            $"{Weather(weatherCode)} · {temperatureC:0.0} °C · wind {windSpeedMs:0.0} m/s {CompassPoint(windDirectionDeg)}");
}
