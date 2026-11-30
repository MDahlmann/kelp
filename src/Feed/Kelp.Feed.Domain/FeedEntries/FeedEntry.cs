namespace Kelp.Feed.Domain.FeedEntries;

/// <summary>
/// One line of the Feed, built only from an event. An entry is identified by its Kind plus the Trip (or, for a
/// CatchLogged entry, the Catch) it is about, so a redelivered event can't add a second one; the database enforces it.
/// </summary>
public class FeedEntry
{
    public Guid Id { get; init; }
    public FeedEntryKind Kind { get; private set; }
    public Guid AnglerId { get; private set; }

    /// <summary>The event's own timestamp, not when the event arrived. The Feed is ordered by it.</summary>
    public DateTimeOffset OccurredAt { get; private set; }

    public Guid TripId { get; private set; }

    /// <summary>The Catch a CatchLogged entry is about. Every other Kind has none.</summary>
    public Guid? CatchId { get; private set; }

    public string? SpotName { get; private set; }

    // Parameterless constructor for EF purposes
    private FeedEntry() { }

    private FeedEntry(FeedEntryKind kind, Guid anglerId, DateTimeOffset occurredAt, Guid tripId, string? spotName)
    {
        if (tripId == Guid.Empty) throw new DomainException("A Feed entry needs a Trip.", nameof(tripId));
        if (anglerId == Guid.Empty) throw new DomainException("A Feed entry needs an Angler.", nameof(anglerId));

        Id = Guid.NewGuid();
        Kind = kind;
        AnglerId = anglerId;
        OccurredAt = occurredAt;
        TripId = tripId;
        SpotName = string.IsNullOrWhiteSpace(spotName) ? null : spotName.Trim();
    }

    /// <summary>The entry for a started Trip. It occurred at <paramref name="startedAt"/> and has no Catch.</summary>
    public static FeedEntry TripStarted(Guid tripId, Guid anglerId, string? spotName, DateTimeOffset startedAt)
        => new(FeedEntryKind.TripStarted, anglerId, startedAt, tripId, spotName);
}
