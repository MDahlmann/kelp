using Dapr.Client;
using Kelp.Catches.Application;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Catches.Infrastructure.Catches;
using Kelp.Catches.Infrastructure.KnownTrips;
using Kelp.Catches.Infrastructure.RefitInterfaces;
using Kelp.ServiceDefaults.Anglers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Kelp.Catches.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "catchesdb";

    // Dapr's InvocationHandler turns http://trips/... into a call through the sidecar to the app with this id. Service
    // discovery runs first and passes the host through only because the AppHost gives Catches no reference to Trips:
    // a WithReference(trips) on catches would make it rewrite the host before Dapr sees it, and break the call.
    private const string TripsAppId = "trips";

    // The same for Conditions, where the Conditions invocation resiliency policy applies. The AppHost gives Catches no
    // reference to Conditions either.
    private const string ConditionsAppId = "conditions";

    extension(IServiceCollection collection)
    {
        public IServiceCollection AddInfrastructureServices(IConfiguration configuration)
        {
            collection.AddDbContext<CatchesDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));

            collection.AddScoped<ICommandDispatcher, CommandDispatcher>();
            collection.AddScoped<IQueryDispatcher, QueryDispatcher>();
            collection.AddScoped<ICatchRepository, CatchRepository>();
            collection.AddScoped<IKnownTripRepository, KnownTripRepository>();
            collection.AddScoped<ITripsLookup, TripsLookup>();
            collection.AddRefitGeneratedClient<ITripsApi>(TripsJsonContext.Default)
                .ConfigureHttpClient(client => client.BaseAddress = new Uri($"http://{TripsAppId}"))
                .AddHttpMessageHandler(() => new InvocationHandler())
                .AddAnglerForwarding();
            collection.AddScoped<IConditionsLookup, ConditionsLookup>();
            // Conditions is a system endpoint, called from a subscription that has no Angler, so no header is forwarded.
            collection.AddRefitGeneratedClient<IConditionsApi>(ConditionsJsonContext.Default)
                .ConfigureHttpClient(client => client.BaseAddress = new Uri($"http://{ConditionsAppId}"))
                .AddHttpMessageHandler(() => new InvocationHandler());
            collection.AddScoped<IQueryHandler<GetCatchesQuery, List<CatchResponse>>, GetCatchesQueryHandler>();
            collection.AddScoped<IQueryHandler<GetSpeciesQuery, List<SpeciesResponse>>, GetSpeciesQueryHandler>();
            return collection;
        }
    }

    extension(IServiceProvider services)
    {
        /// <summary>Applies pending migrations. The API calls it at startup in Development only.</summary>
        public async Task MigrateCatchesDatabaseAsync()
        {
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<CatchesDbContext>().Database.MigrateAsync();
        }
    }
}
