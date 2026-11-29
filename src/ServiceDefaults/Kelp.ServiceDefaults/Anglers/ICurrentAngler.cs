namespace Kelp.ServiceDefaults.Anglers;

/// <summary>
/// The Angler acting in the current request. Only API projects read it, and pass the id on into commands.
/// </summary>
public interface ICurrentAngler
{
    /// <summary>
    /// The acting Angler's id. Throws on a system endpoint, which has no Angler.
    /// </summary>
    Guid Id { get; }
}
