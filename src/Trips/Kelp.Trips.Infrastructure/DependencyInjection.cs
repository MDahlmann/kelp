using Dapr.Client;
using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Kelp.Trips.Infrastructure.RefitInterfaces;
using Kelp.Trips.Infrastructure.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Kelp.Trips.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "tripsdb";

    // Dapr's InvocationHandler turns http://conditions/... into a call through the sidecar, where the Conditions
    // invocation resiliency policy applies. As in Catches, the AppHost gives Trips no reference to Conditions, so
    // service discovery passes the host through for Dapr to see.
    private const string ConditionsAppId = "conditions";

    extension(IServiceCollection collection)
    {
        public IServiceCollection AddInfrastructureServices(IConfiguration configuration)
        {
            collection.AddDbContext<TripsDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));

            collection.AddScoped<ICommandDispatcher, CommandDispatcher>();
            collection.AddScoped<IQueryDispatcher, QueryDispatcher>();
            collection.AddScoped<ITripRepository, TripRepository>();
            collection.AddScoped<IConditionsLookup, ConditionsLookup>();
            // Conditions is a system endpoint, called from a subscription that has no Angler, so no header is forwarded.
            collection.AddRefitGeneratedClient<IConditionsApi>(ConditionsJsonContext.Default)
                .ConfigureHttpClient(client => client.BaseAddress = new Uri($"http://{ConditionsAppId}"))
                .AddHttpMessageHandler(() => new InvocationHandler());
            collection.AddScoped<IQueryHandler<GetTripQuery, TripResponse>, GetTripQueryHandler>();
            collection.AddScoped<IQueryHandler<GetActiveTripsQuery, List<ActiveTripResponse>>, GetActiveTripsQueryHandler>();
            collection.AddScoped<IQueryHandler<GetAnglerTripsQuery, List<TripResponse>>, GetAnglerTripsQueryHandler>();
            return collection;
        }
    }

    extension(IServiceProvider services)
    {
        /// <summary>Applies pending migrations. The API calls it at startup in Development only.</summary>
        public async Task MigrateTripsDatabaseAsync()
        {
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<TripsDbContext>().Database.MigrateAsync();
        }
    }
}
