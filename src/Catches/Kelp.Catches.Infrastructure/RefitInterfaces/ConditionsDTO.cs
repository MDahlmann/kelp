namespace Kelp.Catches.Infrastructure.RefitInterfaces;

/// <summary>Catches' own copy of the Conditions service's answer (ADR 0003).</summary>
public record ConditionsDTO(
    double TemperatureC,
    double WindSpeedMs,
    int WindDirectionDeg,
    int WeatherCode,
    DateTimeOffset ObservedAt);
