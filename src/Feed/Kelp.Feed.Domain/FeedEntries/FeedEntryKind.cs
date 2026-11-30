namespace Kelp.Feed.Domain.FeedEntries;

/// <summary>What happened: the event a Feed entry was built from.</summary>
public enum FeedEntryKind
{
    TripStarted,
    CatchLogged,
    TripFinished
}
