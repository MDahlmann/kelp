using System.Diagnostics.CodeAnalysis;

namespace Kelp.Catches.Domain.Catches;

/// <summary>
/// A fish an Angler logged on one of their Trips. Whether the Trip is the Angler's and still active is a rule across
/// aggregates, so the Log Catch handler checks it against the KnownTrip.
/// </summary>
public class Catch
{
    public const int SpotNameMaxLength = 60;
    public const int NoteMaxLength = 500;

    public Guid Id { get; init; }
    public Guid TripId { get; private set; }
    public Guid AnglerId { get; private set; }
    public Species Species { get; private set; }
    public decimal? LengthCm { get; private set; }
    public decimal? WeightKg { get; private set; }
    public string? SpotName { get; private set; }
    public string? Note { get; private set; }
    public Location? Location { get; private set; }
    public DateTimeOffset LoggedAt { get; private set; }

    /// <summary>The weather where and when the Catch was logged, once captured. It may never arrive.</summary>
    public Conditions? Conditions { get; private set; }

    /// <summary>
    /// Whether Conditions should still be captured: the Catch has a location to ask about and no Conditions yet.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Location))]
    public bool NeedsConditions => Location != null && Conditions == null;

    // Parameterless constructor for EF purposes
    private Catch() { }

    private Catch(
        Guid tripId,
        Guid anglerId,
        Species species,
        decimal? lengthCm,
        decimal? weightKg,
        string? spotName,
        string? note,
        Location? location,
        DateTimeOffset loggedAt)
    {
        if (tripId == Guid.Empty) throw new DomainException("A Catch needs a Trip.", nameof(tripId));
        if (anglerId == Guid.Empty) throw new DomainException("A Catch needs an Angler.", nameof(anglerId));
        if (lengthCm <= 0) throw new DomainException("The length must be more than zero.", nameof(lengthCm));
        if (weightKg <= 0) throw new DomainException("The weight must be more than zero.", nameof(weightKg));

        Id = Guid.NewGuid();
        TripId = tripId;
        AnglerId = anglerId;
        Species = species;
        LengthCm = lengthCm;
        WeightKg = weightKg;
        SpotName = NormalizeText(spotName, SpotNameMaxLength, "The Spot name", nameof(spotName));
        Note = NormalizeText(note, NoteMaxLength, "The note", nameof(note));
        Location = location;
        LoggedAt = loggedAt;
    }

    /// <summary>
    /// Logs a Catch at <paramref name="loggedAt"/>, which comes from the server clock. A blank Spot name or note means
    /// none.
    /// </summary>
    public static Catch Log(
        Guid tripId,
        Guid anglerId,
        Species species,
        decimal? lengthCm,
        decimal? weightKg,
        string? spotName,
        string? note,
        Location? location,
        DateTimeOffset loggedAt)
        => new(tripId, anglerId, species, lengthCm, weightKg, spotName, note, location, loggedAt);

    /// <summary>
    /// Records the Conditions captured where the Catch was logged. Only a Catch that <see cref="NeedsConditions"/>
    /// takes them: the first Conditions stand.
    /// </summary>
    public void RecordConditions(Conditions conditions)
    {
        if (!NeedsConditions)
            throw new DomainException("Only a Catch with a location and no Conditions yet can take Conditions.", nameof(conditions));

        Conditions = conditions;
    }

    private static string? NormalizeText(string? text, int maxLength, string what, string paramName)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var trimmed = text.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainException($"{what} can be at most {maxLength} characters.", paramName);

        return trimmed;
    }
}
