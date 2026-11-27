using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Kelp.ServiceDefaults.Tests.Outbox;

public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        await using var db = CreateDbContext();
        await db.Database.EnsureCreatedAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public OutboxTestDbContext CreateDbContext()
        => new(new DbContextOptionsBuilder<OutboxTestDbContext>().UseNpgsql(ConnectionString).Options);
}
