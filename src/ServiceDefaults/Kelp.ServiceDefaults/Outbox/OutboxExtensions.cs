using System.Text.Json;
using Kelp.ServiceDefaults.Dapr;
using Microsoft.EntityFrameworkCore;

namespace Kelp.ServiceDefaults.Outbox;

public static class OutboxExtensions
{
    private const int TopicMaxLength = 200;

    extension(ModelBuilder modelBuilder)
    {
        /// <summary>
        /// Maps <see cref="OutboxMessage"/> to the <c>OutboxMessages</c> table. Call it from <c>OnModelCreating</c>.
        /// </summary>
        public ModelBuilder AddOutboxMessages()
        {
            modelBuilder.Entity<OutboxMessage>(e =>
            {
                e.ToTable("OutboxMessages");
                e.HasKey(m => m.Id);
                e.Property(m => m.Id).ValueGeneratedNever();
                e.Property(m => m.Topic).HasMaxLength(TopicMaxLength).IsRequired();
                e.Property(m => m.Payload).IsRequired();
                e.HasIndex(m => m.SentAt);
            });

            return modelBuilder;
        }
    }

    extension(DbContext db)
    {
        /// <summary>
        /// Adds the event as an unsent outbox row for <paramref name="topic"/>. Nothing is written until the caller's
        /// <c>SaveChangesAsync()</c>, which commits it together with the entity.
        /// </summary>
        public OutboxMessage AddToOutbox<TEvent>(string topic, TEvent @event)
        {
            var payload = JsonSerializer.Serialize(@event, KelpJson.SerializerOptions);
            var message = new OutboxMessage(topic, payload, DateTimeOffset.UtcNow);
            db.Set<OutboxMessage>().Add(message);
            return message;
        }
    }
}
