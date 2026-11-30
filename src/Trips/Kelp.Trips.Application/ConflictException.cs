namespace Kelp.Trips.Application;

/// <summary>
/// The request clashes with the current state, such as starting a second active Trip. The API answers it with
/// <c>409</c> and the message.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
