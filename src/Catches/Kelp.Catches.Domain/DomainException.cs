namespace Kelp.Catches.Domain;

/// <summary>
/// A domain rule was broken. The API answers it with <c>400</c> and the message.
/// </summary>
public class DomainException : Exception
{
    public string? ParamName { get; }

    public DomainException(string message, string? paramName = null) : base(message)
    {
        ParamName = paramName;
    }
}
