using System.Net;
using System.Net.Http.Json;
using Kelp.Bff.RefitInterfaces;
using Kelp.Bff.TripDetail;
using Kelp.ServiceDefaults.Anglers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Kelp.Bff.Tests.RefitInterfaces;

/// <summary>
/// The real Trips and Catches Refit clients behind Trip Detail, with the Dapr sidecar faked. Covers the wiring that the
/// mocked clients in the other tests skip: the app ids, the routes, the JSON and the forwarded Angler header.
/// </summary>
public class BackendsWiringTests : IAsyncDisposable
{
    private static readonly Guid AnglerId = Guid.Parse("a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961");
    private static readonly Guid TripId = Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f");

    private readonly FakeSidecarHandler _sidecar = new();
    private readonly WebApplicationFactory<Program> _factory;

    public BackendsWiringTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient(UniqueName.ForType<ITripsApi>()).ConfigurePrimaryHttpMessageHandler(() => _sidecar);
            services.AddHttpClient(UniqueName.ForType<ICatchesApi>()).ConfigurePrimaryHttpMessageHandler(() => _sidecar);
        }));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task GetTripDetail_Given_AnAngler_Then_AsksTripsAndCatchesThroughDaprWithTheAnglersHeader()
    {
        // Arrange
        _sidecar.Answers["trips"] = $$"""
            {"id":"{{TripId}}","anglerId":"{{AnglerId}}","spotName":"Old mill weir","startedAt":"2026-06-14T05:12:33+00:00","finishedAt":null,"catchCount":1}
            """;
        _sidecar.Answers["catches"] = $$"""
            [{"id":"8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e","tripId":"{{TripId}}","anglerId":"{{AnglerId}}","species":"Pike","lengthCm":54.5,"weightKg":1.85,"spotName":"Reed bed","note":"On a spinner","loggedAt":"2026-06-14T06:41:18+00:00"}]
            """;
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/views/trip-detail/{TripId}");
        request.Headers.Add(AnglerHeader.Name, AnglerId.ToString());

        // Act
        var response = await client.SendAsync(request, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<TripDetailResponse>(Ct);
        var requests = _sidecar.Requests;
        Assert.Multiple(() =>
        {
            Assert.Equal("Old mill weir", detail?.Trip.SpotName);
            Assert.Equal("Pike", Assert.Single(detail?.Catches ?? []).Species);
            Assert.Contains(requests, r => r.Uri.AbsolutePath.EndsWith($"/v1.0/invoke/trips/method/api/trips/{TripId}"));
            Assert.Contains(requests, r => r.Uri.AbsolutePath.EndsWith("/v1.0/invoke/catches/method/api/catches")
                                           && r.Uri.Query == $"?tripId={TripId}");
            Assert.All(requests, r => Assert.Equal([AnglerId.ToString()], r.AnglerIds));
        });
    }
}
