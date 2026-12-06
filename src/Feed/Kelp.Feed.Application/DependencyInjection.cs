using Kelp.Feed.Application.FeedEntries;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Feed.Application;

public static class DependencyInjection
{
    extension(IServiceCollection collection)
    {
        public IServiceCollection AddApplicationServices()
        {
            collection.AddScoped<ICommandHandler<RecordTripStartedCommand>, RecordTripStartedCommandHandler>();
            collection.AddScoped<ICommandHandler<RecordCatchLoggedCommand>, RecordCatchLoggedCommandHandler>();
            collection.AddScoped<ICommandHandler<RecordTripFinishedCommand>, RecordTripFinishedCommandHandler>();
            collection.AddScoped<ICommandHandler<RecordTripConditionsCommand>, RecordTripConditionsCommandHandler>();
            collection.AddScoped<ICommandHandler<RecordCatchConditionsCommand>, RecordCatchConditionsCommandHandler>();
            return collection;
        }
    }
}
