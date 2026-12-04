namespace Kelp.Trips.Application.Trips;

public static class FinishTripMessages
{
    /// <summary>
    /// The <c>409</c> message, used both by the handler's check and by the repository when the database catches a
    /// second finish that raced past it.
    /// </summary>
    public const string AlreadyFinished = "This Trip has already been finished.";
}
