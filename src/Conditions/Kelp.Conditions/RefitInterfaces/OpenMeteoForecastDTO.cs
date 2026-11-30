using System.Text.Json.Serialization;

namespace Kelp.Conditions.RefitInterfaces;

public sealed record OpenMeteoForecastDTO
{
    /// <summary>The format Open-Meteo uses for hourly times, e.g. <c>2026-11-27T09:00</c>.</summary>
    public const string HourFormat = "yyyy-MM-dd'T'HH:mm";

    [JsonPropertyName("hourly")]
    public required OpenMeteoHourlyDTO Hourly { get; init; }
}

/// <summary>
/// Open-Meteo's hourly block: one array per variable, all indexed like <see cref="Time"/>. A value is null when the
/// model has no data for that hour.
/// </summary>
public sealed record OpenMeteoHourlyDTO
{
    [JsonPropertyName("time")]
    public List<string> Time { get; init; } = [];

    [JsonPropertyName("temperature_2m")]
    public List<double?> Temperature2m { get; init; } = [];

    [JsonPropertyName("wind_speed_10m")]
    public List<double?> WindSpeed10m { get; init; } = [];

    [JsonPropertyName("wind_direction_10m")]
    public List<int?> WindDirection10m { get; init; } = [];

    [JsonPropertyName("weather_code")]
    public List<int?> WeatherCode { get; init; } = [];
}
