using Kelp.Trips.Application;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Trips.Infrastructure;

public class QueryDispatcher : IQueryDispatcher
{
    private readonly IServiceProvider _serviceProvider;

    public QueryDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task<TResult> DispatchAsync<TQuery, TResult>(TQuery query) where TQuery : IQuery<TResult>
        => _serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResult>>().HandleAsync(query);
}
