namespace Kelp.Feed.Application.FeedEntries;

/// <summary>Adds the CatchLogged entry for a <c>catch-logged</c> event. A redelivered event changes nothing.</summary>
public record RecordCatchLoggedCommand(
    Guid CatchId,
    Guid TripId,
    Guid AnglerId,
    string Species,
    decimal? LengthCm,
    decimal? WeightKg,
    string? SpotName,
    DateTimeOffset LoggedAt) : ICommand;
