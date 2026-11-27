using System.Text.Json;
using Dapr.Client;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kelp.ServiceDefaults.Tests.Outbox;

public class OutboxPublisherTests : IAsyncLifetime
{
    private const string Topic = "trip-started";

    private readonly PostgresFixture _postgres;
    private readonly Mock<DaprClient> _daprClient = new();

    public OutboxPublisherTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    // xUnit creates this class once per test, so this resets after every test. That is stricter than §12's "after
    // each test class", which these tests need: a row left unsent by one test would be published by the next.
    public async ValueTask DisposeAsync()
    {
        await _postgres.ResetAsync();
    }

    [Fact]
    public async Task PublishPendingAsync_Given_UnsentRow_Then_PublishesWithRowIdAsCloudEventIdAndMarksSent()
    {
        // Arrange
        var rowId = await AddRowAsync(new SampleEvent(Guid.Parse("8a1d2f3e-4b5c-4d6e-8f70-91a2b3c4d5e6"), SampleKind.Started));
        Dictionary<string, string>? sentMetadata = null;
        JsonElement? sentData = null;
        _daprClient
            .Setup(d => d.PublishEventAsync("pubsub", Topic, It.IsAny<JsonElement>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .Callback((string _, string _, JsonElement data, Dictionary<string, string> metadata, CancellationToken _) =>
            {
                sentData = data;
                sentMetadata = metadata;
            })
            .Returns(Task.CompletedTask);
        var publisher = BuildPublisher();

        // Act
        await publisher.PublishPendingAsync(TestContext.Current.CancellationToken);

        // Assert
        var row = await FindRowAsync(rowId);
        Assert.Multiple(() =>
        {
            Assert.Equal(rowId.ToString(), sentMetadata?["cloudevent.id"]);
            Assert.Equal("""{"tripId":"8a1d2f3e-4b5c-4d6e-8f70-91a2b3c4d5e6","kind":"Started"}""", sentData?.GetRawText());
            Assert.NotNull(row.SentAt);
        });
    }

    [Fact]
    public async Task PublishPendingAsync_Given_PublishFails_Then_LeavesRowUnsent()
    {
        // Arrange
        var rowId = await AddRowAsync(new SampleEvent(Guid.NewGuid(), SampleKind.Started));
        _daprClient
            .Setup(d => d.PublishEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<JsonElement>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("sidecar unreachable"));
        var publisher = BuildPublisher();

        // Act
        await publisher.PublishPendingAsync(TestContext.Current.CancellationToken);

        // Assert
        var row = await FindRowAsync(rowId);
        Assert.Null(row.SentAt);
    }

    [Fact]
    public async Task PublishPendingAsync_Given_AlreadySentRow_Then_DoesNotPublishItAgain()
    {
        // Arrange
        await AddRowAsync(new SampleEvent(Guid.NewGuid(), SampleKind.Started));
        var publisher = BuildPublisher();
        await publisher.PublishPendingAsync(TestContext.Current.CancellationToken);

        // Act
        await publisher.PublishPendingAsync(TestContext.Current.CancellationToken);

        // Assert
        _daprClient.Verify(
            d => d.PublishEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<JsonElement>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_Given_PublisherDisabled_Then_PublishesNothing()
    {
        // Arrange
        await AddRowAsync(new SampleEvent(Guid.NewGuid(), SampleKind.Started));
        var publisher = BuildPublisher(services => services.DisableOutboxPublisher());

        // Act
        await publisher.StartAsync(TestContext.Current.CancellationToken);
        await publisher.ExecuteTask!;

        // Assert
        _daprClient.Verify(
            d => d.PublishEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<JsonElement>(), It.IsAny<Dictionary<string, string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private OutboxPublisher<OutboxTestDbContext> BuildPublisher(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<OutboxTestDbContext>(options => options.UseNpgsql(_postgres.ConnectionString));
        services.AddSingleton(_daprClient.Object);
        services.AddOutboxPublisher<OutboxTestDbContext>();
        configure?.Invoke(services);

        return services.BuildServiceProvider().GetRequiredService<OutboxPublisher<OutboxTestDbContext>>();
    }

    private async Task<Guid> AddRowAsync(SampleEvent sampleEvent)
    {
        await using var db = _postgres.CreateDbContext();
        var row = db.AddToOutbox(Topic, sampleEvent);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return row.Id;
    }

    private async Task<OutboxMessage> FindRowAsync(Guid rowId)
    {
        await using var db = _postgres.CreateDbContext();
        return await db.Set<OutboxMessage>()
            .AsNoTracking()
            .SingleAsync(m => m.Id == rowId, TestContext.Current.CancellationToken);
    }

    public record SampleEvent(Guid TripId, SampleKind Kind);

    public enum SampleKind
    {
        Started
    }
}
