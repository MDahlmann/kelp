using Kelp.Feed.API.Endpoints;
using Kelp.ServiceDefaults;

namespace Kelp.Feed.API;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
        builder.Services.AddDaprClient();

        var app = builder.Build();

        app.UseCloudEvents();
        app.MapSubscribeHandler();
        app.MapDefaultEndpoints();
        app.MapFeedSubscriptionEndpoints();

        await app.RunAsync();
    }
}
