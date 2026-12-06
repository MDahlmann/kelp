namespace Kelp.Catches.Application.Catches;

/// <summary>
/// Conditions couldn't answer, even after the invocation retries. The capture's subscription answers <c>RETRY</c>.
/// </summary>
public class ConditionsUnavailableException : Exception
{
    public ConditionsUnavailableException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}
