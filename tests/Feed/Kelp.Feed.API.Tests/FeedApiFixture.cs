using Kelp.Feed.API.Tests;
using Kelp.Feed.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;

// One Postgres container and one running Feed API for the whole test project (§12 Tests).
[assembly: AssemblyFixture(typeof(FeedApiFixture))]

// The Feed lists every entry, so test classes sharing the database one at a time is what keeps them isolated.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Kelp.Feed.API.Tests;

public class FeedApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private Respawner _respawner = null!;

    public FeedApiFactory Factory { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        // The factory runs in Development, so starting it applies the migrations, as a fresh machine would.
        Factory = new FeedApiFactory(_container.GetConnectionString());
        Factory.CreateClient().Dispose();

        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = ["__EFMigrationsHistory"]
        });
    }

    public async ValueTask DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _container.DisposeAsync();
    }

    /// <summary>A client that acts as <paramref name="anglerId"/>, or as nobody when it's <c>null</c>.</summary>
    public HttpClient CreateClient(Guid? anglerId)
    {
        var client = Factory.CreateClient();
        if (anglerId is { } id) client.DefaultRequestHeaders.Add("X-Angler-Id", id.ToString());
        return client;
    }

    /// <summary>A fresh scope for reaching the API's services directly, such as its repository.</summary>
    public AsyncServiceScope CreateScope() => Factory.Services.CreateAsyncScope();

    public FeedDbContext GetDbContext(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<FeedDbContext>();

    /// <summary>Empties every table, so the next test class starts from a clean database.</summary>
    public async Task ResetAsync()
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
    }
}
