using System.Diagnostics.CodeAnalysis;

namespace Kelp.Trips.Domain.Trips;

/// <summary>
/// One fishing outing by one Angler. A Trip is active until it is finished. At most one active Trip per Angler is a
/// rule across Trips, so the Start Trip handler checks it and the database enforces it.
/// </summary>
public class Trip
{
    public const int SpotNameMaxLength = 60;

    public Guid Id { get; init; }
    public Guid AnglerId { get; private set; }
    public string? SpotName { get; private set; }
    public Location? StartLocation { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }

    /// <summary>The weather where and when the Trip started, once captured. It may never arrive.</summary>
    public Conditions? Conditions { get; private set; }

    private readonly List<CountedCatch> _countedCatches = [];

    /// <summary>The Catches logged on this Trip that Trips has heard of.</summary>
    public IReadOnlyCollection<CountedCatch> CountedCatches => _countedCatches;

    /// <summary>How many distinct Catches were logged on this Trip: the size of <see cref="CountedCatches"/>.</summary>
    public int CatchCount => _countedCatches.Count;

    public bool IsActive => FinishedAt == null;

    /// <summary>
    /// Whether Conditions should still be captured: the Trip has a start location to ask about and no Conditions yet.
    /// </summary>
    [MemberNotNullWhen(true, nameof(StartLocation))]
    public bool NeedsConditions => StartLocation != null && Conditions == null;

    // Parameterless constructor for EF purposes
#pragma warning disable CS8618
    private Trip() { }
#pragma warning restore CS8618

    private Trip(Guid anglerId, string? spotName, Location? startLocation, DateTimeOffset startedAt)
    {
        if (anglerId == Guid.Empty) throw new DomainException("A Trip needs an Angler.", nameof(anglerId));

        Id = Guid.NewGuid();
        AnglerId = anglerId;
        SpotName = NormalizeSpotName(spotName);
        StartLocation = startLocation;
        StartedAt = startedAt;
    }

    /// <summary>
    /// Starts a Trip at <paramref name="startedAt"/>, which comes from the server clock. A blank Spot name means none.
    /// </summary>
    public static Trip Start(Guid anglerId, string? spotName, Location? startLocation, DateTimeOffset startedAt)
        => new(anglerId, spotName, startLocation, startedAt);

    /// <summary>
    /// Counts a logged Catch against the Trip. Returns <c>false</c>, and changes nothing, if it was already counted.
    /// </summary>
    public bool CountCatch(Guid catchId)
    {
        if (catchId == Guid.Empty) throw new DomainException("A counted Catch needs an id.", nameof(catchId));
        if (_countedCatches.Any(c => c.CatchId == catchId)) return false;

        _countedCatches.Add(new CountedCatch(Id, catchId));
        return true;
    }

    /// <summary>
    /// Records the Conditions captured where the Trip started. Only a Trip that <see cref="NeedsConditions"/> takes
    /// them: the first Conditions stand.
    /// </summary>
    public void RecordConditions(Conditions conditions)
    {
        if (!NeedsConditions)
            throw new DomainException("Only a Trip with a start location and no Conditions yet can take Conditions.", nameof(conditions));

        Conditions = conditions;
    }

    /// <summary>
    /// Finishes the Trip at <paramref name="finishedAt"/>, which comes from the server clock. Returns <c>false</c>, and
    /// changes nothing, if it was already finished.
    /// </summary>
    public bool Finish(DateTimeOffset finishedAt)
    {
        if (!IsActive) return false;
        if (finishedAt < StartedAt)
            throw new DomainException("A Trip can't finish before it started.", nameof(finishedAt));

        FinishedAt = finishedAt;
        return true;
    }

    private static string? NormalizeSpotName(string? spotName)
    {
        if (string.IsNullOrWhiteSpace(spotName)) return null;

        var trimmed = spotName.Trim();
        if (trimmed.Length > SpotNameMaxLength)
            throw new DomainException($"The Spot name can be at most {SpotNameMaxLength} characters.", nameof(spotName));

        return trimmed;
    }
}
