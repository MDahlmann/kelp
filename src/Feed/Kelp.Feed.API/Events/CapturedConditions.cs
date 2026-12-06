namespace Kelp.Feed.API.Events;

/// <summary>
/// Feed's own copy of the Conditions inside the <c>…-conditions-captured</c> events (ADR 0003). It must match the
/// <c>conditions</c> object of <c>contracts/events/trip-conditions-captured.json</c> and
/// <c>contracts/events/catch-conditions-captured.json</c>.
/// </summary>
public record CapturedConditions(
    double TemperatureC,
    double WindSpeedMs,
    int WindDirectionDeg,
    int WeatherCode,
    DateTimeOffset ObservedAt);
