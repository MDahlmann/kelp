using System.Text.Json;
using System.Text.Json.Nodes;
using Kelp.Feed.Application.FeedEntries;
using Kelp.Feed.Domain.FeedEntries;
using Kelp.ServiceDefaults.Dapr;

namespace Kelp.Feed.API.Tests.Events;

public class FeedEntryUpsertedEventTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);
    private static readonly DateTimeOffset LoggedAt = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);
    private static readonly DateTimeOffset FinishedAt = new(2026, 6, 14, 9, 47, 5, TimeSpan.Zero);

    // Each golden sample's values, built as Feed builds the event.
    private static readonly Dictionary<string, FeedEntryUpsertedEvent> SampleEvents = new()
    {
        ["feed-entry-upserted.trip-started.json"] = new(
            Guid.Parse("1a2b3c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d"), FeedEntryKind.TripStarted, AnglerId, StartedAt, TripId,
            null, "Old mill weir", null, null, null, null, null, null),
        ["feed-entry-upserted.catch-logged.json"] = new(
            Guid.Parse("2b3c4d5e-6f7a-4b8c-9d0e-1f2a3b4c5d6e"), FeedEntryKind.CatchLogged, AnglerId, LoggedAt, TripId,
            Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e"), "The deep bend", "RainbowTrout", 54.5m, 1.85m, null, null, null),
        ["feed-entry-upserted.trip-finished.json"] = new(
            Guid.Parse("3c4d5e6f-7a8b-4c9d-0e1f-2a3b4c5d6e7f"), FeedEntryKind.TripFinished, AnglerId, FinishedAt, TripId,
            null, null, null, null, null, StartedAt, FinishedAt, 3)
    };

    [Theory]
    [InlineData("feed-entry-upserted.trip-started.json")]
    [InlineData("feed-entry-upserted.catch-logged.json")]
    [InlineData("feed-entry-upserted.trip-finished.json")]
    public void Serialize_Given_TheGoldenSamplesValues_Then_MatchesTheGoldenSampleApartFromConditions(string sample)
    {
        // Arrange
        var golden = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", sample)))!.AsObject();
        // Feed keeps no Conditions until Trip Conditions (#33) and Catch Conditions (#34) add them to the entry.
        golden.Remove("conditions");

        // Act
        var serialized = JsonNode.Parse(JsonSerializer.Serialize(SampleEvents[sample], KelpJson.SerializerOptions));

        // Assert
        Assert.True(
            JsonNode.DeepEquals(golden, serialized),
            $"Expected {golden.ToJsonString()} but got {serialized?.ToJsonString()}");
    }
}
