namespace Kelp.Trips.Contracts.Models.TripModels;

/// <summary>
/// A Trip. It is active while <see cref="FinishedAt"/> is <c>null</c>. <see cref="CatchCount"/> is how many distinct
/// Catches Trips has heard of, so it may trail a Catch logged a moment ago. <see cref="Conditions"/> are the weather where
/// the Trip started: <c>null</c> until they are captured a moment after the start, and for good if the Trip has no
/// start location or Conditions couldn't answer.
/// </summary>
public record TripResponse(
    Guid Id,
    Guid AnglerId,
    string? SpotName,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    int CatchCount,
    ConditionsResponse? Conditions = null);
