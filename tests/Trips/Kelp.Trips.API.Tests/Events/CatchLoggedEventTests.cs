using System.Text.Json;
using System.Text.Json.Serialization;
using Kelp.ServiceDefaults.Dapr;
using Kelp.Trips.API.Events;

namespace Kelp.Trips.API.Tests.Events;

public class CatchLoggedEventTests
{
    [Fact]
    public void Deserialize_Given_TheGoldenSample_Then_FillsEveryFieldOfTripsCopy()
    {
        // Arrange
        var golden = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "catch-logged.json"));
        // A sample field the copy lacks, or a copy field the sample lacks, fails here instead of going silently missing.
        var strict = new JsonSerializerOptions(KelpJson.SerializerOptions)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true
        };

        // Act
        var catchLogged = JsonSerializer.Deserialize<CatchLoggedEvent>(golden, strict);

        // Assert
        Assert.Equal(
            new CatchLoggedEvent(
                Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e"),
                Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01"),
                Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d"),
                "RainbowTrout",
                54.5m,
                1.85m,
                "The deep bend",
                new DateTimeOffset(2026, 6, 14, 6, 41, 18, TimeSpan.Zero)),
            catchLogged);
    }
}
