using Kelp.Feed.Application;
using Kelp.Feed.Application.FeedEntries;
using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Feed.API.Endpoints;

public static class FeedEndpoints
{
    extension(WebApplication app)
    {
        // Every route needs X-Angler-Id (UseCurrentAngler answers 401 without it), so none calls RequireAuthorization.
        public void MapFeedEndpoints()
        {
            app.MapGet("/api/feed", async (DateTimeOffset? before, int? take, IQueryDispatcher dispatcher) =>
            {
                var entries = await dispatcher.DispatchAsync<GetFeedQuery, List<FeedEntryResponse>>(new GetFeedQuery(before, take));
                return Results.Ok(entries);
            });
        }
    }
}
