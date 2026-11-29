using Kelp.ServiceDefaults.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Kelp.ServiceDefaults.Tests.Outbox;

public class OutboxTestDbContext(DbContextOptions<OutboxTestDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddOutboxMessages();
    }
}
