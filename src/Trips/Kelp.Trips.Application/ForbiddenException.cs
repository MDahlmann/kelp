namespace Kelp.Trips.Application;

/// <summary>
/// The Angler may not do this, such as finishing another Angler's Trip. The API answers it with <c>403</c> and the
/// message.
/// </summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message)
    {
    }
}
