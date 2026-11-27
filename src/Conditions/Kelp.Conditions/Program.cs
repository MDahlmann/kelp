using Kelp.Conditions.Endpoints;
using Kelp.ServiceDefaults;

namespace Kelp.Conditions;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
        builder.Services.AddDaprClient();
        builder.Services.AddConditionsServices(builder.Configuration);

        var app = builder.Build();

        app.MapDefaultEndpoints();
        app.MapConditionsEndpoints();

        await app.RunAsync();
    }
}
