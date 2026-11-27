namespace Kelp.ServiceDefaults.Outbox;

/// <summary>
/// Settings for <see cref="OutboxPublisher{TDbContext}"/>.
/// </summary>
public class OutboxPublisherOptions
{
    /// <summary>
    /// When false the publisher never runs. API tests turn it off and assert the outbox row instead.
    /// </summary>
    public bool Enabled { get; set; } = true;

    public string PubSubName { get; set; } = "pubsub";

    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(1);

    public int BatchSize { get; set; } = 50;
}
