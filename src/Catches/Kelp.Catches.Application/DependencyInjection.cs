using Kelp.Catches.Application.Catches;
using Kelp.Catches.Application.KnownTrips;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Catches.Application;

public static class DependencyInjection
{
    extension(IServiceCollection collection)
    {
        public IServiceCollection AddApplicationServices()
        {
            collection.AddScoped<ICommandHandler<LogCatchCommand, Guid>, LogCatchCommandHandler>();
            collection.AddScoped<ICommandHandler<CaptureCatchConditionsCommand>, CaptureCatchConditionsCommandHandler>();
            collection.AddScoped<ICommandHandler<RecordTripStartedCommand>, RecordTripStartedCommandHandler>();
            collection.AddScoped<ICommandHandler<RecordTripFinishedCommand>, RecordTripFinishedCommandHandler>();
            return collection;
        }
    }
}
