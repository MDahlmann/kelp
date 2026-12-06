using Kelp.Catches.Domain.Catches;

namespace Kelp.Catches.Application.Catches;

/// <summary>
/// Stores Catches and the events they announce. Events added with <c>AddToOutbox</c> are written by the same
/// <see cref="SaveChangesAsync"/> as the Catch (ADR 0002).
/// </summary>
public interface ICatchRepository
{
    Task AddCatchAsync(Catch loggedCatch);

    /// <summary>The Catch, tracked so changes to it are saved, or <c>null</c> if there is none.</summary>
    Task<Catch?> GetByIdAsync(Guid catchId);

    /// <summary>Queues <c>catch-logged</c> for the outbox. Nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void AddToOutbox(CatchLoggedEvent catchLogged);

    /// <summary>Queues <c>catch-conditions-captured</c> for the outbox. Nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void AddToOutbox(CatchConditionsCapturedEvent catchConditionsCaptured);

    /// <summary>Commits the changes and queued events together.</summary>
    Task SaveChangesAsync();
}
