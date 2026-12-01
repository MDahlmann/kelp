namespace Kelp.Trips.Contracts.Models.TripModels;

/// <summary>
/// A Trip. It is active while <see cref="FinishedAt"/> is <c>null</c>. <see cref="CatchCount"/> is how many distinct
/// Catches Trips has heard of, so it may trail a Catch logged a moment ago.
/// </summary>
public record TripResponse(Guid Id, Guid AnglerId, string? SpotName, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt, int CatchCount);
