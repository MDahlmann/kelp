using Kelp.Trips.Application.Trips;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Trips.Application;

public static class DependencyInjection
{
    extension(IServiceCollection collection)
    {
        public IServiceCollection AddApplicationServices()
        {
            collection.AddScoped<ICommandHandler<StartTripCommand, Guid>, StartTripCommandHandler>();
            collection.AddScoped<ICommandHandler<FinishTripCommand>, FinishTripCommandHandler>();
            collection.AddScoped<ICommandHandler<CountCatchCommand>, CountCatchCommandHandler>();
            collection.AddScoped<ICommandHandler<CaptureTripConditionsCommand>, CaptureTripConditionsCommandHandler>();
            return collection;
        }
    }
}
