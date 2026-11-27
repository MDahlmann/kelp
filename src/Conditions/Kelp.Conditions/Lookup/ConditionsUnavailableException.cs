namespace Kelp.Conditions.Lookup;

/// <summary>
/// Open-Meteo failed, timed out or had no values for the hour. The caller gets an error status rather than empty
/// Conditions, so its resiliency policy and <c>RETRY</c> take over.
/// </summary>
public class ConditionsUnavailableException : Exception
{
    public ConditionsUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
