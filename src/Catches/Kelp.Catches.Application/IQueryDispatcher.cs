namespace Kelp.Catches.Application;

/// <summary>Sends a query to its registered handler.</summary>
public interface IQueryDispatcher
{
    Task<TResult> DispatchAsync<TQuery, TResult>(TQuery query) where TQuery : IQuery<TResult>;
}
