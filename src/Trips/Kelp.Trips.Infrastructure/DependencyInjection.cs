using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Kelp.Trips.Infrastructure.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Trips.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "tripsdb";

    extension(IServiceCollection collection)
    {
        public IServiceCollection AddInfrastructureServices(IConfiguration configuration)
        {
            collection.AddDbContext<TripsDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));

            collection.AddScoped<ICommandDispatcher, CommandDispatcher>();
            collection.AddScoped<IQueryDispatcher, QueryDispatcher>();
            collection.AddScoped<ITripRepository, TripRepository>();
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
