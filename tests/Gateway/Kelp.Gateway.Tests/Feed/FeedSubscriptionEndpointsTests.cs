using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Kelp.Gateway.Feed;
using Microsoft.AspNetCore.SignalR.Client;

namespace Kelp.Gateway.Tests.Feed;

public class FeedSubscriptionEndpointsTests : IClassFixture<GatewayFactory>
{
    private readonly GatewayFactory _factory;

    public FeedSubscriptionEndpointsTests(GatewayFactory factory)
    {
        _factory = factory;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string GoldenEntry
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "feed-entry-upserted.catch-logged.json"));

    [Fact]
    public async Task FeedEntryUpserted_Given_AConnectedClient_Then_DeliversThePayloadUnchangedAsEntryUpserted()
    {
        // Arrange
        await using var connection = CreateHubConnection(Guid.NewGuid());
        var received = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<JsonElement>(FeedHub.EntryUpsertedMessage, entry => received.TrySetResult(entry));
        await connection.StartAsync(Ct);

        // Act
        var response = await _factory.CreateClient().PostAsync("/subscriptions/feed-entry-upserted", WrapCloudEvent(GoldenEntry), Ct);

        // Assert
        var entry = await received.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct);
        var expected = JsonNode.Parse(GoldenEntry);
        var actual = JsonNode.Parse(entry.GetRawText());
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(JsonNode.DeepEquals(expected, actual), $"Expected {expected?.ToJsonString()} but got {actual?.ToJsonString()}");
        });
    }

    [Fact]
    public async Task FeedEntryUpserted_Given_NoConnectedClients_Then_AnswersSuccess()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsync("/subscriptions/feed-entry-upserted", WrapCloudEvent(GoldenEntry), Ct);

        // Assert
        var status = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString();
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("SUCCESS", status);
        });
    }

    private HubConnection CreateHubConnection(Guid anglerId) => _factory.CreateFeedHubConnection(anglerId.ToString());

    // Dapr delivers the event wrapped in a CloudEvent envelope; UseCloudEvents unwraps its data for the endpoint.
    private static StringContent WrapCloudEvent(string data)
    {
        var cloudEvent = new JsonObject
        {
            ["specversion"] = "1.0",
            ["id"] = Guid.NewGuid().ToString(),
            ["source"] = "feed",
            ["type"] = "com.dapr.event.sent",
            ["topic"] = "feed-entry-upserted",
            ["pubsubname"] = "pubsub",
            ["datacontenttype"] = "application/json",
            ["data"] = JsonNode.Parse(data)
        };

        return new StringContent(cloudEvent.ToJsonString(), Encoding.UTF8, "application/cloudevents+json");
    }
}
