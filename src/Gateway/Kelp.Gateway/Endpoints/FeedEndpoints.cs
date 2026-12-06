using Kelp.Gateway.Feed;

namespace Kelp.Gateway.Endpoints;

public static class FeedEndpoints
{
    extension(WebApplication app)
    {
        // Every gateway-reachable endpoint needs an Angler, so a connection without an access token is refused with 401.
        public void MapFeedEndpoints()
        {
            app.MapHub<FeedHub>(FeedHub.Path)
                .RequireAuthorization();
        }
    }
}
