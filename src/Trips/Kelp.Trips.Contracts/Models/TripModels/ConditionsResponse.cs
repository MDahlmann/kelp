namespace Kelp.Trips.Contracts.Models.TripModels;

/// <summary>
/// The weather where a Trip started: °C, metres per second, degrees and a WMO weather code. <see cref="ObservedAt"/>
/// is the start of the hourly slot the values come from, in UTC.
/// </summary>
public record ConditionsResponse(
    double TemperatureC,
    double WindSpeedMs,
    int WindDirectionDeg,
    int WeatherCode,
    DateTimeOffset ObservedAt);
