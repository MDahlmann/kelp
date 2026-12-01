namespace Kelp.Catches.Application.KnownTrips;

/// <summary>
/// Trips couldn't be asked about a Trip that Catches has no local copy of. The API answers it with <c>503</c>.
/// </summary>
public class TripsUnavailableException : Exception
{
    public TripsUnavailableException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}
