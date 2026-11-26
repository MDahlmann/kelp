using CommunityToolkit.Aspire.Hosting.Dapr;
using Microsoft.Extensions.DependencyInjection;

var builder = DistributedApplication.CreateBuilder(args);

// Every sidecar reads only the repo's component folder and config, never the `dapr init` defaults (ADR 0004).
var daprComponentsPath = Path.Combine("..", "..", "..", "dapr", "components");
var daprConfigPath = Path.Combine("..", "..", "..", "dapr", "config.yaml");

// The password is generated into the AppHost's user-secrets on first run and never committed.
// Aspire publishes the container's ports on 127.0.0.1 and its proxies for 5672/15672 listen on loopback only.
// That is Aspire's default rather than set here, so re-check it with netstat after an Aspire upgrade.
var rabbitmq = builder.AddRabbitMQ("rabbitmq", port: 5672)
    .WithManagementPlugin(port: 15672)
    .WithDataVolume();

builder.AddDapr();

// The Toolkit starts each sidecar (its `<sidecar>-cli` executable) without waiting for RabbitMQ, and daprd exits
// when the pubsub component can't connect. Hold every sidecar back until RabbitMQ is healthy.
var sidecarCliNames = new HashSet<string>();
builder.Eventing.Subscribe<BeforeResourceStartedEvent>(async (@event, ct) =>
{
    if (!sidecarCliNames.Contains(@event.Resource.Name)) return;

    var notifications = @event.Services.GetRequiredService<ResourceNotificationService>();
    await notifications.WaitForResourceHealthyAsync(rabbitmq.Resource.Name, ct);
});

var trips = builder.AddProject<Projects.Kelp_Trips_API>("trips")
    .WithDaprSidecar(sidecar => ConfigureSidecar(sidecar, "trips"))
    .WaitFor(rabbitmq);

builder.AddProject<Projects.Kelp_Feed_API>("feed")
    .WithDaprSidecar(sidecar => ConfigureSidecar(sidecar, "feed"))
    .WaitFor(rabbitmq);

builder.AddProject<Projects.Kelp_Gateway>("gateway")
    .WithDaprSidecar(sidecar => ConfigureSidecar(sidecar, "gateway"))
    .WithExternalHttpEndpoints()
    .WaitFor(rabbitmq)
    .WaitFor(trips);

builder.Build().Run();

void ConfigureSidecar(IResourceBuilder<IDaprSidecarResource> sidecar, string appId)
{
    sidecarCliNames.Add($"{sidecar.Resource.Name}-cli");

    sidecar
        .WithOptions(new DaprSidecarOptions
        {
            AppId = appId,
            ResourcesPaths = [daprComponentsPath],
            Config = daprConfigPath,
            DaprListenAddresses = "127.0.0.1",
            // kelp uses no actors or jobs, so don't dial the `dapr init` placement and scheduler services.
            PlacementHostAddress = "",
            SchedulerHostAddress = "",
        })
        // The pubsub component reads this through the `envsecrets` (secretstores.local.env) component.
        .WithAnnotation(new EnvironmentCallbackAnnotation(context =>
            context.EnvironmentVariables["RABBITMQ_PASSWORD"] = rabbitmq.Resource.PasswordParameter));
}
