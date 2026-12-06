using System.Text.Json;
using Dapr;
using Kelp.Gateway.Feed;
using Microsoft.AspNetCore.SignalR;

namespace Kelp.Gateway.Endpoints;

public static class FeedSubscriptionEndpoints
{
    private const string PubSubName = "pubsub";
    private const string FeedEntryUpsertedTopic = "feed-entry-upserted";

    extension(WebApplication app)
    {
        // Relays each Feed change to every open Feed screen. It always answers SUCCESS: broadcasting to nobody is fine,
        // and a browser that missed it refetches on reconnect. Anyone who can reach the gateway could post here; that
        // gap is accepted for the local demo (ADR 0001).
        public void MapFeedSubscriptionEndpoints()
        {
            app.MapPost("/subscriptions/feed-entry-upserted", async (JsonElement entry, IHubContext<FeedHub> hub) =>
            {
                await hub.Clients.All.SendAsync(FeedHub.EntryUpsertedMessage, entry);
                return Results.Ok(new { status = "SUCCESS" });
            })
            .WithTopic(PubSubName, FeedEntryUpsertedTopic);
        }
    }
}
