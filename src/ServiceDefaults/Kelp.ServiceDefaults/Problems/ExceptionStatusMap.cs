namespace Kelp.ServiceDefaults.Problems;

/// <summary>
/// Maps a service's own exception types to HTTP status codes. <see cref="KeyNotFoundException"/> is mapped to
/// <c>404</c> already. An exception also matches the entry for any of its base types, nearest first.
/// </summary>
public sealed class ExceptionStatusMap
{
    private readonly Dictionary<Type, int> _statusCodes = new()
    {
        [typeof(KeyNotFoundException)] = 404
    };

    /// <summary>
    /// Answers <typeparamref name="TException"/> with <paramref name="statusCode"/> and its message.
    /// </summary>
    public ExceptionStatusMap Add<TException>(int statusCode) where TException : Exception
    {
        _statusCodes[typeof(TException)] = statusCode;
        return this;
    }

    internal int? FindStatusCode(Exception exception)
    {
        for (var type = exception.GetType(); type != null; type = type.BaseType)
        {
            if (_statusCodes.TryGetValue(type, out var statusCode)) return statusCode;
        }

        return null;
    }
}
