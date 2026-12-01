using Kelp.Bff.Endpoints;
using Kelp.ServiceDefaults;
using Kelp.ServiceDefaults.Anglers;
using Kelp.ServiceDefaults.Dapr;
using Kelp.ServiceDefaults.Problems;

namespace Kelp.Bff;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
        builder.Services
            .AddKelpJson()
            .AddCurrentAngler()
            .AddKelpProblemDetails()
            .AddBffServices();

        var app = builder.Build();

        app.UseExceptionHandler();
        app.UseCurrentAngler();

        app.MapDefaultEndpoints();
        app.MapViewEndpoints();

        await app.RunAsync();
    }
}
