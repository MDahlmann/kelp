using System.Text.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Client.RefitInterfaces;
using Kelp.Feed.Contracts.Models.FeedModels;
using Kelp.Trips.Contracts.Models.TripModels;
using Refit;

namespace Kelp.AppHost.Tests;

/// <summary>
/// The one end-to-end test over the real system: Aspire, the Dapr sidecars, RabbitMQ, Postgres and YARP. It reaches
/// every service only through the gateway, so it also checks ADR 0004's gate. CI leaves it out (Category=E2E).
/// </summary>
public class GatewaySmokeTests
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan PollTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    private const string Species = "RainbowTrout";

    // Every app the round trip passes through. Their sidecars report no health to Aspire, so the test then reads
    // each service through the gateway before writing anything.
    private static readonly string[] RoundTripApps = ["gateway", "trips", "catches", "feed", "bff"];

    [Fact]
    [Trait("Category", "E2E")]
    public async Task StartTripAndLogCatch_Given_FreshAppHost_Then_TripDetailAndFeedShowThem()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // The testing builder moves every port by default, but the Dapr components dial RabbitMQ and Redis on the fixed
        // ports the AppHost gives them, so a sidecar would exit at startup. Stop any running kelp stack first, or those
        // ports are taken.
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Kelp_AppHost>(
            ["DcpPublisher:RandomizePorts=false"], ct);
        await using var app = await builder.BuildAsync(ct);

        using var startupCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        startupCts.CancelAfter(StartupTimeout);
        var startingUp = "the AppHost to start";
        try
        {
            await app.StartAsync(startupCts.Token);
            foreach (var resource in RoundTripApps)
            {
                startingUp = $"'{resource}' to become healthy";
                await app.ResourceNotifications.WaitForResourceHealthyAsync(resource, startupCts.Token);
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            Assert.Fail($"Timed out after {StartupTimeout.TotalMinutes:0} min waiting for {startingUp}.");
        }

        // The data volumes outlive a run, so a fresh Angler can't already have an active Trip.
        var anglerId = Guid.NewGuid();
        using var gateway = app.CreateHttpClient("gateway");
        gateway.DefaultRequestHeaders.Add("X-Angler-Id", anglerId.ToString());

        TApi GatewayApi<TApi>() => RestService.ForGenerated<TApi>(gateway, GatewayJsonContext.Default);
        var tripsApi = GatewayApi<ITripsApi>();
        var catchesApi = GatewayApi<ICatchesApi>();
        var viewsApi = GatewayApi<IViewsApi>();
        var feedApi = GatewayApi<IFeedApi>();

        // Pub/sub drops an event published before the subscriber's sidecar has subscribed, so wait until the gateway
        // reaches each service through its sidecar.
        await PollUntilAsync("Trips to answer through the gateway", tripsApi.GetActiveTripsAsync, _ => true, ct);
        await PollUntilAsync("Catches to answer through the gateway", catchesApi.GetSpeciesAsync, _ => true, ct);
        await PollUntilAsync("Feed to answer through the gateway",
            token => feedApi.GetFeedAsync(take: 1, cancellationToken: token), _ => true, ct);

        // Act
        var tripId = await tripsApi.StartTripAsync(new StartTripRequest("E2E Spot", null), ct);
        var catchId = await catchesApi.LogCatchAsync(
            new LogCatchRequest(tripId, Species, 42.5m, null, null, "E2E smoke test", null), ct);

        // Assert
        var tripDetail = await PollUntilAsync(
            "Trip Detail (Bff) to show the Catch",
            token => viewsApi.GetTripDetailAsync(tripId, token),
            detail => detail.Catches.Any(c => c.Id == catchId),
            ct);

        var tripEntries = await PollUntilAsync(
            "the Feed to show the TripStarted and CatchLogged entries",
            async token => (await feedApi.GetFeedAsync(take: 100, cancellationToken: token))
                .Where(e => e.TripId == tripId)
                .ToList(),
            entries => entries.Any(e => e.Kind == FeedEntryKind.TripStarted)
                && entries.Any(e => e.Kind == FeedEntryKind.CatchLogged && e.CatchId == catchId),
            ct);

        Assert.Multiple(() =>
        {
            Assert.Equal(anglerId, tripDetail.Trip.AnglerId);
            Assert.False(tripDetail.CatchesUnavailable);
            Assert.Equal(Species, Assert.Single(tripDetail.Catches).Species);
            Assert.All(tripEntries, e => Assert.Equal(anglerId, e.AnglerId));
        });
    }

    /// <summary>
    /// Reads <paramref name="read"/> until <paramref name="isDone"/> holds, for at most <see cref="PollTimeout"/>. A failed
    /// read counts as not done yet. On timeout it fails with what it waited for and the last value or error it saw.
    /// </summary>
    private static async Task<T> PollUntilAsync<T>(string waitingFor, Func<CancellationToken, Task<T>> read, Func<T, bool> isDone,
        CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(PollTimeout);
        var lastSeen = "no answer at all";

        try
        {
            while (true)
            {
                try
                {
                    var value = await read(timeoutCts.Token);
                    if (isDone(value)) return value;
                    lastSeen = JsonSerializer.Serialize(value);
                }
                catch (ApiException ex)
                {
                    lastSeen = $"{(int)ex.StatusCode} {ex.StatusCode}: {ex.Content}";
                }
                catch (HttpRequestException ex)
                {
                    lastSeen = ex.Message;
                }

                await Task.Delay(PollInterval, timeoutCts.Token);
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            Assert.Fail($"Timed out after {PollTimeout.TotalSeconds:0}s waiting for {waitingFor}. Last seen: {lastSeen}");
            throw;
        }
    }
}
