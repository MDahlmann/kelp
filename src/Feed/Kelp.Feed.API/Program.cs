using Kelp.Feed.API.Endpoints;
using Kelp.Feed.Application;
using Kelp.Feed.Domain;
using Kelp.Feed.Infrastructure;
using Kelp.ServiceDefaults;
using Kelp.ServiceDefaults.Anglers;
using Kelp.ServiceDefaults.Dapr;
using Kelp.ServiceDefaults.Outbox;
using Kelp.ServiceDefaults.Problems;

namespace Kelp.Feed.API;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
        builder.Services
            .AddKelpDapr()
            .AddCurrentAngler()
            .AddKelpProblemDetails(map => map
                .Add<DomainException>(StatusCodes.Status400BadRequest))
            .AddApplicationServices()
            .AddInfrastructureServices(builder.Configuration)
            .AddOutboxPublisher<FeedDbContext>();

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            await app.Services.MigrateFeedDatabaseAsync();
        }

        app.UseExceptionHandler();
        app.UseCloudEvents();
        app.UseCurrentAngler();

        app.MapSubscribeHandler().AsSystemEndpoint();
        app.MapDefaultEndpoints();
        app.MapFeedEndpoints();
        app.MapFeedSubscriptionEndpoints();

        await app.RunAsync();
    }
}
