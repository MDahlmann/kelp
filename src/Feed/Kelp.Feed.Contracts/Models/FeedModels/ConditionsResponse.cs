namespace Kelp.Feed.Contracts.Models.FeedModels;

/// <summary>
/// The weather on a Feed entry: °C, metres per second, degrees and a WMO weather code. <see cref="ObservedAt"/> is
/// the start of the hourly slot the values come from, in UTC.
/// </summary>
public record ConditionsResponse(
    double TemperatureC,
    double WindSpeedMs,
    int WindDirectionDeg,
    int WeatherCode,
    DateTimeOffset ObservedAt);
