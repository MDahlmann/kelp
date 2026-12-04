using Kelp.ServiceDefaults;
using Kelp.ServiceDefaults.Anglers;
using Kelp.ServiceDefaults.Dapr;
using Kelp.ServiceDefaults.Outbox;
using Kelp.ServiceDefaults.Problems;
using Kelp.Trips.API.Endpoints;
using Kelp.Trips.Application;
using Kelp.Trips.Domain;
using Kelp.Trips.Infrastructure;

namespace Kelp.Trips.API;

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
                .Add<DomainException>(StatusCodes.Status400BadRequest)
                .Add<ForbiddenException>(StatusCodes.Status403Forbidden)
                .Add<ConflictException>(StatusCodes.Status409Conflict))
            .AddApplicationServices()
            .AddInfrastructureServices(builder.Configuration)
            .AddOutboxPublisher<TripsDbContext>()
            .AddSingleton(TimeProvider.System);

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            await app.Services.MigrateTripsDatabaseAsync();
        }

        app.UseExceptionHandler();
        app.UseCloudEvents();
        app.UseCurrentAngler();

        app.MapSubscribeHandler().AsSystemEndpoint();
        app.MapDefaultEndpoints();
        app.MapTripEndpoints();
        app.MapTripsSubscriptionEndpoints();

        await app.RunAsync();
    }
}
