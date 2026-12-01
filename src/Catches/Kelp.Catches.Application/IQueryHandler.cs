namespace Kelp.Catches.Application;

/// <summary>Answers one kind of query.</summary>
public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query);
}
