using Kelp.Catches.Application;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Catches.Infrastructure;

public class CommandDispatcher : ICommandDispatcher
{
    private readonly IServiceProvider _serviceProvider;

    public CommandDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task DispatchAsync<TCommand>(TCommand command) where TCommand : ICommand
        => _serviceProvider.GetRequiredService<ICommandHandler<TCommand>>().HandleAsync(command);

    public Task<TResponse> DispatchAsync<TCommand, TResponse>(TCommand command) where TCommand : ICommand<TResponse>
        => _serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>().HandleAsync(command);
}
