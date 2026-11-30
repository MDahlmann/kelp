namespace Kelp.Trips.Application.Trips;

public static class StartTripMessages
{
    /// <summary>
    /// The <c>409</c> message, used both by the handler's check and by the repository when the database catches a
    /// second start that raced past it.
    /// </summary>
    public const string AlreadyActive = "You already have an active Trip. Finish it before starting a new one.";
}
