#:property PublishAot=false

// Seeds kelp with demo data, so the demo doesn't start from an empty Feed. Dev only.
//
// It goes through the Gateway only, as each Angler with their X-Angler-Id header, using the same flows as the browser:
// start a Trip with a Spot name and coordinates, log its Catches, then finish it. The Feed, Conditions and outboxes fill
// exactly as in real use. Nothing is written to a database directly.
//
// USAGE
//   1. Start the system (the AppHost) and wait until the gateway is up.
//   2. From the repo root:
//        dotnet run tools/seed.cs                      # every Trip
//        dotnet run tools/seed.cs -- --batch 1         # only the first half of the Trips
//        dotnet run tools/seed.cs -- --batch 2         # only the second half, e.g. a day later
//      The gateway defaults to http://localhost:5100. Pass --gateway <url> or set KELP_GATEWAY_URL to change it.
//
// Timestamps come from the servers' clocks and aren't backdated, so run it for real 1–2 days before the demo,
// optionally as batch 1 and batch 2 on different days.
//
// It runs once and has no idempotency logic: running it twice creates every Trip twice.
//
// RESET
//   Stop the AppHost, delete the three Postgres data volumes (trips-db, catches-db, feed-db; `docker volume ls`
//   lists them under kelp.apphost-…), start the AppHost again and seed again. Redis has no volume, and the RabbitMQ
//   volume holds no Trips or Catches, so it can stay.

using System.Net.Http.Json;

var gateway = ReadOption("--gateway") ?? Environment.GetEnvironmentVariable("KELP_GATEWAY_URL") ?? "http://localhost:5100";
var batch = ReadOption("--batch");

var mikkel = Guid.Parse("a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961");
var jonas = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");
var sofie = Guid.Parse("0e7d4a91-3c52-4b8e-a6f0-91d2b7c3e845");
var anders = Guid.Parse("c8b25f37-e4a0-4d19-b3c6-7f5e1a9d2084");

// The Angler ids are the ones in src/Client/Kelp.Client/wwwroot/anglers.json.
List<SeedTrip> trips =
[
    new(mikkel, "Skjern Å", new(55.9254, 8.4987),
    [
        new("Salmon", 82, 6.1m, null, "Took the fly right at the tail of the pool."),
        new("BrownTrout", 41, 0.9m, null, null),
    ]),
    new(jonas, "Stevns Klint", new(55.2846, 12.4471),
    [
        new("SeaTrout", 48, 1.3m, null, null),
        new("SeaTrout", 55, 1.9m, "The boulder reef", "Silver and fresh from the sea."),
        new("SeaTrout", 39, 0.7m, null, "Released."),
    ]),
    new(sofie, "Esrum Sø", new(56.0013, 12.3695),
    [
        new("Pike", 74, 3.2m, "Reed bed by the boat ramp", null),
        new("Perch", 31, 0.4m, null, null),
        new("Perch", 28, 0.3m, null, null),
        new("Pike", 61, 1.9m, null, "On a perch-pattern spinner."),
    ]),
    new(anders, "Gudenå at Randers", new(56.4609, 10.0364),
    [
        new("Grayling", 38, 0.6m, null, "First grayling of the year."),
    ]),
    new(mikkel, "Isefjord, Hornsherred", new(55.8492, 11.8497),
    [
        new("SeaTrout", 52, 1.6m, null, null),
        new("SeaTrout", 44, null, null, null),
    ]),
    new(sofie, "Karup Å", new(56.3042, 9.1704),
    [
        new("BrownTrout", 46, 1.1m, null, null),
        new("RainbowTrout", 45, 1.2m, "Below the bridge", "An escapee, by the fins."),
        new("BrownTrout", 35, null, null, "Released."),
    ]),
];

var half = (trips.Count + 1) / 2;
trips = batch switch
{
    null => trips,
    "1" => trips[..half],
    "2" => trips[half..],
    _ => throw new ArgumentException("--batch must be 1 or 2."),
};

using var http = new HttpClient { BaseAddress = new Uri(gateway) };
Console.WriteLine($"Seeding {trips.Count} Trips through {gateway}");

try
{
    foreach (var trip in trips)
    {
        await SeedTripAsync(trip);
    }
}
// No idempotency, so a failure part-way leaves the Trips seeded so far; reset before seeding again.
catch (Exception ex) when (ex is HttpRequestException or TimeoutException)
{
    Console.Error.WriteLine($"Seeding stopped: {ex.Message}");
    return 1;
}

await PrintFeedSummaryAsync();
return 0;

async Task SeedTripAsync(SeedTrip trip)
{
    var tripId = await SendAsync<Guid>(trip.AnglerId, HttpMethod.Post, "/api/trips",
        new StartTripRequest(trip.SpotName, trip.Location));
    Console.WriteLine($"Started {trip.SpotName} ({tripId})");

    for (var i = 0; i < trip.Catches.Count; i++)
    {
        // A short pause gives every Feed entry its own moment, as a real Trip would.
        await Task.Delay(TimeSpan.FromSeconds(2));

        var seedCatch = trip.Catches[i];
        await SendAsync<Guid>(trip.AnglerId, HttpMethod.Post, "/api/catches", new LogCatchRequest(
            tripId,
            seedCatch.Species,
            seedCatch.LengthCm,
            seedCatch.WeightKg,
            seedCatch.SpotName,
            seedCatch.Note,
            NearBy(trip.Location, i)));
        Console.WriteLine($"  Logged {seedCatch.Species}");
    }

    // Trips counts Catches from catch-logged events and puts that count on trip-finished, so finishing before it has
    // heard of them all would show too few Catches on the Feed's TripFinished entry.
    await WaitForCatchCountAsync(trip.AnglerId, tripId, trip.Catches.Count);

    // Answers 204 with no body.
    (await SendCheckedAsync(trip.AnglerId, HttpMethod.Post, $"/api/trips/{tripId}/finish", null)).Dispose();
    Console.WriteLine($"Finished {trip.SpotName}");
}

async Task WaitForCatchCountAsync(Guid anglerId, Guid tripId, int expected)
{
    var timeout = TimeSpan.FromSeconds(30);
    var deadline = DateTimeOffset.UtcNow + timeout;
    while (true)
    {
        var current = await SendAsync<TripResponse>(anglerId, HttpMethod.Get, $"/api/trips/{tripId}", null);
        if (current.CatchCount >= expected) return;
        if (DateTimeOffset.UtcNow > deadline)
        {
            throw new TimeoutException(
                $"Trips heard of {current.CatchCount} of {expected} Catches on {tripId} within {timeout.TotalSeconds} s.");
        }

        await Task.Delay(TimeSpan.FromMilliseconds(500));
    }
}

async Task PrintFeedSummaryAsync()
{
    // Conditions are captured a moment after each entry, so give the last ones time to arrive.
    await Task.Delay(TimeSpan.FromSeconds(5));

    // The Feed is the same for every Angler; the header is only there because every route needs one.
    var feed = await SendAsync<List<FeedEntryResponse>>(mikkel, HttpMethod.Get, "/api/feed?take=50", null);
    Console.WriteLine();
    Console.WriteLine("Newest Feed entries:");
    foreach (var group in feed.GroupBy(e => e.Kind))
    {
        var withConditions = group.Count(e => e.Conditions is not null);
        Console.WriteLine($"  {group.Key}: {group.Count()} ({withConditions} with Conditions)");
    }
}

async Task<T> SendAsync<T>(Guid anglerId, HttpMethod method, string path, object? body)
{
    using var response = await SendCheckedAsync(anglerId, method, path, body);
    return await response.Content.ReadFromJsonAsync<T>()
        ?? throw new HttpRequestException($"{method} {path} answered with an empty body.");
}

async Task<HttpResponseMessage> SendCheckedAsync(Guid anglerId, HttpMethod method, string path, object? body)
{
    using var request = new HttpRequestMessage(method, path);
    request.Headers.Add("X-Angler-Id", anglerId.ToString());
    if (body is not null) request.Content = JsonContent.Create(body);

    var response = await http.SendAsync(request);
    if (response.IsSuccessStatusCode) return response;

    var problem = await response.Content.ReadAsStringAsync();
    response.Dispose();
    throw new HttpRequestException($"{method} {path} answered {(int)response.StatusCode}: {problem}");
}

// Each Catch a few dozen metres from the Trip's start, so they don't all share one point.
static Coordinates NearBy(Coordinates start, int index)
    => new(start.Latitude + 0.0004 * (index + 1), start.Longitude + 0.0003 * (index % 2 == 0 ? 1 : -1));

string? ReadOption(string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

record Coordinates(double Latitude, double Longitude);

record SeedCatch(string Species, decimal? LengthCm, decimal? WeightKg, string? SpotName, string? Note);

record SeedTrip(Guid AnglerId, string SpotName, Coordinates Location, List<SeedCatch> Catches);

// The script's own copies of the gateway's contracts, holding only the fields it sends or reads.
record StartTripRequest(string? SpotName, Coordinates? Location);

record LogCatchRequest(
    Guid TripId,
    string Species,
    decimal? LengthCm,
    decimal? WeightKg,
    string? SpotName,
    string? Note,
    Coordinates? Location);

record TripResponse(int CatchCount);

record FeedEntryResponse(string Kind, object? Conditions);
