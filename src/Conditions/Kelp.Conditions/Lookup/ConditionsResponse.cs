namespace Kelp.Conditions.Lookup;

/// <summary>
/// The weather at a place and hour. <paramref name="ObservedAt"/> is the start of the hourly slot the values come
/// from, in UTC.
/// </summary>
public record ConditionsResponse(
    double TemperatureC,
    double WindSpeedMs,
    int WindDirectionDeg,
    int WeatherCode,
    DateTimeOffset ObservedAt);
