namespace Kelp.Catches.Application;

/// <summary>
/// The request clashes with the current state, such as logging a Catch on a finished Trip. The API answers it with
/// <c>409</c> and the message.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
