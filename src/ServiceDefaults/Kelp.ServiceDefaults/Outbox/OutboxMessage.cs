namespace Kelp.ServiceDefaults.Outbox;

/// <summary>
/// An event waiting in a service's <c>OutboxMessages</c> table, saved in the same <c>SaveChanges</c> as the change it
/// announces (ADR 0002). Its id becomes the CloudEvent id, so every redelivery carries the same id.
/// </summary>
public class OutboxMessage
{
    public Guid Id { get; init; }
    public string Topic { get; private set; }
    public string Payload { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }

    // Parameterless constructor for EF purposes
#pragma warning disable CS8618
    private OutboxMessage() { }
#pragma warning restore CS8618

    internal OutboxMessage(string topic, string payload, DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        Topic = topic;
        Payload = payload;
        CreatedAt = createdAt;
    }

    internal void MarkSent(DateTimeOffset sentAt) => SentAt = sentAt;
}
