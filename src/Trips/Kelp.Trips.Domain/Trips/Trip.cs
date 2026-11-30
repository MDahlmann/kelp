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

    public bool IsActive => FinishedAt == null;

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

    private static string? NormalizeSpotName(string? spotName)
    {
        if (string.IsNullOrWhiteSpace(spotName)) return null;

        var trimmed = spotName.Trim();
        if (trimmed.Length > SpotNameMaxLength)
            throw new DomainException($"The Spot name can be at most {SpotNameMaxLength} characters.", nameof(spotName));

        return trimmed;
    }
}
