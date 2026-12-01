using Kelp.Feed.Application;
using Kelp.Feed.Application.FeedEntries;
using Kelp.Feed.Contracts.Models.FeedModels;
using Kelp.Feed.Infrastructure.FeedEntries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Feed.Infrastructure;

public static class DependencyInjection
{
    private const string ConnectionStringName = "feeddb";

    extension(IServiceCollection collection)
    {
        public IServiceCollection AddInfrastructureServices(IConfiguration configuration)
        {
            collection.AddDbContext<FeedDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));

            collection.AddScoped<ICommandDispatcher, CommandDispatcher>();
            collection.AddScoped<IQueryDispatcher, QueryDispatcher>();
            collection.AddScoped<IFeedEntryRepository, FeedEntryRepository>();
            collection.AddScoped<IQueryHandler<GetFeedQuery, List<FeedEntryResponse>>, GetFeedQueryHandler>();
            return collection;
        }
    }

    extension(IServiceProvider services)
    {
        /// <summary>Applies pending migrations. The API calls it at startup in Development only.</summary>
        public async Task MigrateFeedDatabaseAsync()
        {
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<FeedDbContext>().Database.MigrateAsync();
        }
    }
}
