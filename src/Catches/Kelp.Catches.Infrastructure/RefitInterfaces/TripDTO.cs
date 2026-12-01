namespace Kelp.Catches.Infrastructure.RefitInterfaces;

/// <summary>
/// Catches' own copy of the fields it reads from Trips' <c>TripResponse</c> (ADR 0003). The Trip is active while
/// <see cref="FinishedAt"/> is <c>null</c>.
/// </summary>
public record TripDTO(Guid Id, Guid AnglerId, DateTimeOffset? FinishedAt);
