using Microsoft.AspNetCore.SignalR;

namespace Kelp.Gateway.Feed;

/// <summary>
/// Pushes Feed changes to every open Feed screen. Browsers only listen; nothing is called on the hub. Each connection
/// keeps its Angler id as <c>Context.UserIdentifier</c>.
/// </summary>
public class FeedHub : Hub
{
    public const string Path = "/hubs/feed";

    /// <summary>
    /// A Feed entry was inserted or amended. Its one argument is the <c>feed-entry-upserted</c> payload as Feed published
    /// it: the gateway references no Contracts (ADR 0003), so it passes the JSON on unread.
    /// </summary>
    public const string EntryUpsertedMessage = "EntryUpserted";
}
