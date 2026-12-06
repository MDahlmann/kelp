namespace Kelp.Catches.Contracts.Models.CatchModels;

/// <summary>
/// A logged Catch, as <c>GET /api/catches?tripId=</c> lists it. <see cref="Species"/> is its Species code.
/// <see cref="Conditions"/> are the weather where it was logged: <c>null</c> until they are captured a moment after it
/// is logged, and for good if the Catch has no location or Conditions couldn't answer.
/// </summary>
public record CatchResponse(
    Guid Id,
    Guid TripId,
    Guid AnglerId,
    string Species,
    decimal? LengthCm,
    decimal? WeightKg,
    string? SpotName,
    string? Note,
    DateTimeOffset LoggedAt,
    ConditionsResponse? Conditions = null);
