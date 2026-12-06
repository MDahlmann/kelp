using System.Text.Json;
using Kelp.Client.RefitInterfaces;
using Kelp.Feed.Contracts.Models.FeedModels;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Client.Feed;

/// <summary>
/// The Feed screen's connection to the gateway's Feed hub. It hands each pushed entry to <c>onEntryUpserted</c>, and
/// calls <c>onReconnected</c> after every reconnect, since nothing pushed while it was down is replayed. The selected
/// Angler's id goes as the access token: browsers can't set headers on a WebSocket.
/// </summary>
public sealed class FeedHubConnection : IAsyncDisposable
{
    /// <summary>The hub's path, relative to the gateway origin the client was served from.</summary>
    public const string Path = "hubs/feed";

    private const string EntryUpsertedMessage = "EntryUpserted";

    private readonly HubConnection _connection;

    public FeedHubConnection(Uri hubUrl, Func<Guid?> anglerId, Func<FeedEntryResponse, Task> onEntryUpserted, Func<Task> onReconnected)
    {
        _connection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options => options.AccessTokenProvider = () => Task.FromResult(anglerId()?.ToString()))
            .WithAutomaticReconnect(new KeepRetryingPolicy())
            // The gateway passes Feed's JSON on unread, so it is read here with the same settings as the Refit clients.
            .AddJsonProtocol(options => options.PayloadSerializerOptions.TypeInfoResolverChain.Insert(0, GatewayJsonContext.Default))
            .Build();

        _connection.On<JsonElement>(EntryUpsertedMessage, async json =>
        {
            if (json.Deserialize(GatewayJsonContext.Default.FeedEntryResponse) is { } entry) await onEntryUpserted(entry);
        });
        _connection.Reconnected += _ => onReconnected();
    }

    /// <summary>
    /// Connects unless already connected or reconnecting. A failure is swallowed: the Feed still loads, just not live,
    /// and the next call tries again.
    /// </summary>
    public async Task TryStartAsync(CancellationToken cancellationToken = default)
    {
        if (_connection.State != HubConnectionState.Disconnected) return;

        try
        {
            await _connection.StartAsync(cancellationToken);
        }
        catch (Exception)
        {
            // Left disconnected; the screen's Try again or the next visit connects.
        }
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    // SignalR's default gives up after four attempts (about 42 seconds). A Feed left open should catch up whenever the
    // gateway comes back, so after the quick first attempts it keeps trying every 10 seconds.
    private class KeepRetryingPolicy : IRetryPolicy
    {
        private static readonly TimeSpan[] FirstDelays = [TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5)];
        private static readonly TimeSpan LaterDelay = TimeSpan.FromSeconds(10);

        public TimeSpan? NextRetryDelay(RetryContext retryContext)
            => retryContext.PreviousRetryCount < FirstDelays.Length ? FirstDelays[retryContext.PreviousRetryCount] : LaterDelay;
    }
}
