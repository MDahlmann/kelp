using Kelp.Catches.API.Endpoints;
using Kelp.Catches.Application;
using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Domain;
using Kelp.Catches.Infrastructure;
using Kelp.ServiceDefaults;
using Kelp.ServiceDefaults.Anglers;
using Kelp.ServiceDefaults.Dapr;
using Kelp.ServiceDefaults.Outbox;
using Kelp.ServiceDefaults.Problems;

namespace Kelp.Catches.API;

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
                .Add<ConflictException>(StatusCodes.Status409Conflict)
                .Add<TripsUnavailableException>(StatusCodes.Status503ServiceUnavailable))
            .AddApplicationServices()
            .AddInfrastructureServices(builder.Configuration)
            .AddOutboxPublisher<CatchesDbContext>()
            .AddSingleton(TimeProvider.System);

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            await app.Services.MigrateCatchesDatabaseAsync();
        }

        app.UseExceptionHandler();
        app.UseCloudEvents();
        app.UseCurrentAngler();

        app.MapSubscribeHandler().AsSystemEndpoint();
        app.MapDefaultEndpoints();
        app.MapCatchEndpoints();
        app.MapCatchesSubscriptionEndpoints();

        await app.RunAsync();
    }
}
