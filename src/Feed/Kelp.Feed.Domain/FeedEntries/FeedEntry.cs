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

    /// <summary>The Species code of a CatchLogged entry's Catch, such as <c>RainbowTrout</c>. Every other Kind has none.</summary>
    public string? Species { get; private set; }

    public decimal? LengthCm { get; private set; }
    public decimal? WeightKg { get; private set; }

    /// <summary>When a TripFinished entry's Trip started. Every other Kind has none.</summary>
    public DateTimeOffset? StartedAt { get; private set; }

    /// <summary>When a TripFinished entry's Trip finished, which is also its <see cref="OccurredAt"/>. Every other Kind has none.</summary>
    public DateTimeOffset? FinishedAt { get; private set; }

    /// <summary>How many Catches a TripFinished entry's Trip had when it finished. Every other Kind has none.</summary>
    public int? CatchCount { get; private set; }

    /// <summary>
    /// The weather where a TripStarted entry's Trip started or a CatchLogged entry's Catch was logged, once captured.
    /// They arrive after the entry, and a TripFinished entry never has any.
    /// </summary>
    public Conditions? Conditions { get; private set; }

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

    /// <summary>
    /// The entry for a logged Catch. It occurred at <paramref name="loggedAt"/>, and <paramref name="spotName"/> is the
    /// Catch's own Spot name. <paramref name="species"/> is the Species code, which Feed keeps as an opaque string.
    /// </summary>
    public static FeedEntry CatchLogged(
        Guid catchId,
        Guid tripId,
        Guid anglerId,
        string species,
        decimal? lengthCm,
        decimal? weightKg,
        string? spotName,
        DateTimeOffset loggedAt)
    {
        if (catchId == Guid.Empty) throw new DomainException("A CatchLogged entry needs a Catch.", nameof(catchId));
        if (string.IsNullOrWhiteSpace(species)) throw new DomainException("A CatchLogged entry needs a Species.", nameof(species));

        return new FeedEntry(FeedEntryKind.CatchLogged, anglerId, loggedAt, tripId, spotName)
        {
            CatchId = catchId,
            Species = species,
            LengthCm = lengthCm,
            WeightKg = weightKg
        };
    }

    /// <summary>
    /// Fills in the Conditions captured for this entry's Trip or Catch, replacing any it had, so a redelivered event
    /// changes nothing. A TripFinished entry has no Conditions.
    /// </summary>
    public void ApplyConditions(Conditions conditions)
    {
        if (Kind == FeedEntryKind.TripFinished)
            throw new DomainException("A TripFinished entry has no Conditions.", nameof(conditions));

        Conditions = conditions;
    }

    /// <summary>
    /// The entry for a finished Trip. It occurred at <paramref name="finishedAt"/>, and keeps the Trip's duration and
    /// <paramref name="catchCount"/>. <c>trip-finished</c> carries no Spot name, so it has none.
    /// </summary>
    public static FeedEntry TripFinished(Guid tripId, Guid anglerId, DateTimeOffset startedAt, DateTimeOffset finishedAt, int catchCount)
    {
        if (finishedAt < startedAt) throw new DomainException("A Trip can't finish before it started.", nameof(finishedAt));
        if (catchCount < 0) throw new DomainException("A Catch count can't be negative.", nameof(catchCount));

        return new FeedEntry(FeedEntryKind.TripFinished, anglerId, finishedAt, tripId, null)
        {
            StartedAt = startedAt,
            FinishedAt = finishedAt,
            CatchCount = catchCount
        };
    }
}
