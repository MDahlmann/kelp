using Kelp.Catches.Application;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Catches.Infrastructure.Catches;
using Kelp.Catches.Infrastructure.KnownTrips;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Catches.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "catchesdb";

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
