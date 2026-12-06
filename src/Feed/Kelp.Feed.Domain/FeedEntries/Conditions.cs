namespace Kelp.Feed.Domain.FeedEntries;

/// <summary>
/// The weather where a Trip started or a Catch was logged: °C, metres per second, degrees and a WMO weather code.
/// <see cref="ObservedAt"/> is the start of the hourly slot the values come from, in UTC.
/// </summary>
public record Conditions(
    double TemperatureC,
    double WindSpeedMs,
    int WindDirectionDeg,
    int WeatherCode,
    DateTimeOffset ObservedAt);
