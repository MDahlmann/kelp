using Kelp.ServiceDefaults;
using Kelp.Trips.API.Endpoints;

namespace Kelp.Trips.API;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
        builder.Services.AddDaprClient();
        builder.Services.AddSingleton(TimeProvider.System);

        var app = builder.Build();

        app.MapDefaultEndpoints();
        app.MapTripEndpoints();

        await app.RunAsync();
    }
}
