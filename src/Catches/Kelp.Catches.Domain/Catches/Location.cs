namespace Kelp.Catches.Domain.Catches;

/// <summary>
/// Captured coordinates in decimal degrees, where a Catch was logged. Not the Spot name, which is the Angler's own
/// name for the place.
/// </summary>
public record Location
{
    public double Latitude { get; }
    public double Longitude { get; }

    public Location(double latitude, double longitude)
    {
        // Written as "not inside" so that NaN, which fails every comparison, is rejected too.
        if (!(latitude is >= -90 and <= 90))
            throw new DomainException("Latitude must be between -90 and 90 degrees.", nameof(latitude));
        if (!(longitude is >= -180 and <= 180))
            throw new DomainException("Longitude must be between -180 and 180 degrees.", nameof(longitude));

        Latitude = latitude;
        Longitude = longitude;
    }
}
