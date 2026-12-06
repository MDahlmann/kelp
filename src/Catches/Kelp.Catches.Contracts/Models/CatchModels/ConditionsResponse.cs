namespace Kelp.Catches.Contracts.Models.CatchModels;

/// <summary>
/// The weather where a Catch was logged: °C, metres per second, degrees and a WMO weather code.
/// <see cref="ObservedAt"/> is the start of the hourly slot the values come from, in UTC.
/// </summary>
public record ConditionsResponse(
    double TemperatureC,
    double WindSpeedMs,
    int WindDirectionDeg,
    int WeatherCode,
    DateTimeOffset ObservedAt);
