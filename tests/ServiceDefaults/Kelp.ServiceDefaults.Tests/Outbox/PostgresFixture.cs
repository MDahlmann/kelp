using Kelp.ServiceDefaults.Tests.Outbox;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;

// One Postgres container for the whole test project (§12 Tests).
[assembly: AssemblyFixture(typeof(PostgresFixture))]

namespace Kelp.ServiceDefaults.Tests.Outbox;

public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private Respawner _respawner = null!;

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        await using (var db = CreateDbContext())
        {
            await db.Database.EnsureCreatedAsync();
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"]
        });
    }

    public async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public OutboxTestDbContext CreateDbContext()
        => new(new DbContextOptionsBuilder<OutboxTestDbContext>().UseNpgsql(ConnectionString).Options);

    /// <summary>
    /// Empties every table, so the next test starts from a clean database.
    /// </summary>
    public async Task ResetAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
    }
}
