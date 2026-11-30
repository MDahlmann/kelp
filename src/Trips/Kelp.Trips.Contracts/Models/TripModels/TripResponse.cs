namespace Kelp.Trips.Contracts.Models.TripModels;

/// <summary>A Trip. It is active while <see cref="FinishedAt"/> is <c>null</c>.</summary>
public record TripResponse(Guid Id, Guid AnglerId, string? SpotName, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt);
