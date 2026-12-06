using CommunityToolkit.Aspire.Hosting.Dapr;
using Kelp.AppHost;
using Microsoft.Extensions.DependencyInjection;

var builder = DistributedApplication.CreateBuilder(args);

// Every sidecar reads only the repo's component folder and config, never the `dapr init` defaults (ADR 0004).
var daprComponentsPath = Path.Combine("..", "..", "..", "dapr", "components");
var daprConfigPath = Path.Combine("..", "..", "..", "dapr", "config.yaml");

// Every password is generated into the AppHost's user-secrets on first run and never committed.
// Aspire publishes container ports on 127.0.0.1 and its proxies listen on loopback only. That is Aspire's default
// rather than set here, so re-check it with netstat after an Aspire upgrade.
var rabbitmq = builder.AddRabbitMQ("rabbitmq", port: 5672)
    .WithManagementPlugin(port: 15672)
    .WithDataVolume();

// The Conditions cache is disposable, so Redis has no volume. The statestore component expects plain TCP on port
// 6380, so Aspire must not switch Redis to TLS when a developer certificate is present. The opt-out is still marked
// experimental in Aspire 13.6.5, hence the suppression.
#pragma warning disable ASPIRECERTIFICATES001
var redis = builder.AddRedis("redis", port: 6380)
    .WithoutHttpsCertificate()
    .WithRedisInsight();
#pragma warning restore ASPIRECERTIFICATES001

// One Postgres server per data-owning service. Each service gets only its own database's connection string.
var tripsDb = builder.AddPostgres("trips-db")
    .WithDataVolume()
    .AddDatabase("tripsdb", databaseName: "trips");

var catchesDb = builder.AddPostgres("catches-db")
    .WithDataVolume()
    .AddDatabase("catchesdb", databaseName: "catches");

var feedDb = builder.AddPostgres("feed-db")
    .WithDataVolume()
    .AddDatabase("feeddb", databaseName: "feed");

builder.AddDapr();

// The Toolkit starts each sidecar (its `<sidecar>-cli` executable) without waiting for the containers, and daprd exits
// when a component can't connect. Hold every sidecar back until RabbitMQ and Redis are healthy, and until the
// dead-letter queue exists, so nothing can be dead-lettered before there is a queue to keep it.
var sidecarCliNames = new HashSet<string>();
Task? deadLetterQueueDeclared = null;
var deadLetterQueueLock = new Lock();
builder.Eventing.Subscribe<BeforeResourceStartedEvent>(async (@event, ct) =>
{
    if (!sidecarCliNames.Contains(@event.Resource.Name)) return;

    var notifications = @event.Services.GetRequiredService<ResourceNotificationService>();
    await notifications.WaitForResourceHealthyAsync(rabbitmq.Resource.Name, ct);
    await notifications.WaitForResourceHealthyAsync(redis.Resource.Name, ct);

    // Declared once and shared by every sidecar. A failed or cancelled attempt is retried by the next sidecar start,
    // so one sidecar's cancelled start doesn't block the others for the rest of the run.
    lock (deadLetterQueueLock)
    {
        if (deadLetterQueueDeclared is null or { IsFaulted: true } or { IsCanceled: true })
            deadLetterQueueDeclared = DeclareDeadLetterQueueAsync(ct);
    }
    await deadLetterQueueDeclared;
});

builder.AddProject<Projects.Kelp_Conditions>("conditions")
    .WithDaprSidecar(sidecar => ConfigureSidecar(sidecar, "conditions"))
    .WaitFor(redis);

var trips = builder.AddProject<Projects.Kelp_Trips_API>("trips")
    .WithDaprSidecar(sidecar => ConfigureSidecar(sidecar, "trips"))
    .WithReference(tripsDb)
    .WaitFor(tripsDb)
    .WaitFor(rabbitmq);

var catches = builder.AddProject<Projects.Kelp_Catches_API>("catches")
    .WithDaprSidecar(sidecar => ConfigureSidecar(sidecar, "catches"))
    .WithReference(catchesDb)
    .WaitFor(catchesDb)
    .WaitFor(rabbitmq);

var feed = builder.AddProject<Projects.Kelp_Feed_API>("feed")
    .WithDaprSidecar(sidecar => ConfigureSidecar(sidecar, "feed"))
    .WithReference(feedDb)
    .WaitFor(feedDb)
    .WaitFor(rabbitmq);

var bff = builder.AddProject<Projects.Kelp_Bff>("bff")
    .WithDaprSidecar(sidecar => ConfigureSidecar(sidecar, "bff"));

builder.AddProject<Projects.Kelp_Gateway>("gateway")
    .WithDaprSidecar(sidecar => ConfigureSidecar(sidecar, "gateway"))
    .WithExternalHttpEndpoints()
    .WaitFor(rabbitmq)
    .WaitFor(trips)
    .WaitFor(catches)
    .WaitFor(feed)
    .WaitFor(bff);

builder.Build().Run();

async Task DeclareDeadLetterQueueAsync(CancellationToken ct)
{
    var managementUrl = new Uri(rabbitmq.Resource.ManagementEndpoint.Url);
    var username = await rabbitmq.Resource.UserNameReference.GetValueAsync(ct)
        ?? throw new InvalidOperationException("RabbitMQ has no user name.");
    var password = await rabbitmq.Resource.PasswordParameter.GetValueAsync(ct)
        ?? throw new InvalidOperationException("RabbitMQ has no password.");

    await DeadLetterQueue.DeclareAsync(managementUrl, username, password, ct);
}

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
        // The components read these through the `envsecrets` (secretstores.local.env) component.
        .WithAnnotation(new EnvironmentCallbackAnnotation(context =>
        {
            context.EnvironmentVariables["RABBITMQ_PASSWORD"] = rabbitmq.Resource.PasswordParameter;
            context.EnvironmentVariables["REDIS_PASSWORD"] = redis.Resource.PasswordParameter
                ?? throw new InvalidOperationException("Redis has no password parameter.");
        }));
}
