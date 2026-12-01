namespace Kelp.Catches.Application;

/// <summary>Sends a command to its registered handler.</summary>
public interface ICommandDispatcher
{
    Task DispatchAsync<TCommand>(TCommand command) where TCommand : ICommand;

    Task<TResponse> DispatchAsync<TCommand, TResponse>(TCommand command) where TCommand : ICommand<TResponse>;
}
