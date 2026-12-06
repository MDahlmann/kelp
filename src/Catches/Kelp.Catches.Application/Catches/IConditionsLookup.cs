using Kelp.Catches.Domain.Catches;

namespace Kelp.Catches.Application.Catches;

/// <summary>Asks the Conditions service for the weather at a place and moment.</summary>
public interface IConditionsLookup
{
    /// <summary>
    /// The Conditions at <paramref name="location"/> for the hour of <paramref name="recordedAt"/>. Throws
    /// <see cref="ConditionsUnavailableException"/> if Conditions can't answer.
    /// </summary>
    Task<Conditions> LookupAsync(Location location, DateTimeOffset recordedAt);
}
