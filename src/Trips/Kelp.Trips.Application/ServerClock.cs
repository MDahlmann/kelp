namespace Kelp.Trips.Application;

public static class ServerClock
{
    extension(TimeProvider timeProvider)
    {
        /// <summary>
        /// The server's time, cut to whole microseconds. The database keeps whole microseconds but the clock has 100 ns
        /// ticks, and an event is built before the save, so without this it would carry a time a fraction of a
        /// microsecond off the one <c>GET /api/trips/{id}</c> returns.
        /// </summary>
        public DateTimeOffset GetUtcNowToTheMicrosecond()
        {
            var now = timeProvider.GetUtcNow();
            return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
        }
    }
}
