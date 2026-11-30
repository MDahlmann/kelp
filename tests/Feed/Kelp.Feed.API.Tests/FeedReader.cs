using System.Net.Http.Json;
using Kelp.Feed.Contracts.Models.FeedModels;
using Kelp.ServiceDefaults.Dapr;

namespace Kelp.Feed.API.Tests;

/// <summary>Reads the Feed back through <c>GET /api/feed</c>, for the API tests.</summary>
public static class FeedReader
{
    extension(HttpClient client)
    {
        /// <summary>Reads a <c>GET /api/feed</c> with kelp's JSON settings, so Kind reads as a string.</summary>
        public async Task<List<FeedEntryResponse>> GetFeedAsync(string url = "/api/feed")
            => await client.GetFromJsonAsync<List<FeedEntryResponse>>(url, KelpJson.SerializerOptions, TestContext.Current.CancellationToken) ?? [];
    }
}
