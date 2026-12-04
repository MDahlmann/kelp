using System.Net;
using System.Net.Http.Json;
using Kelp.Bff.TripDetail;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.ServiceDefaults.Anglers;
using Kelp.Trips.Contracts.Models.TripModels;
using Moq;
using Refit;

namespace Kelp.Bff.Tests.Endpoints;

public class ViewEndpointsTests : IAsyncDisposable
{
    private static readonly Guid AnglerId = Guid.Parse("a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961");
    private static readonly Guid TripId = Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f");
    private static readonly TripResponse Trip = new(TripId, AnglerId, "Old mill weir",
        new DateTimeOffset(2026, 6, 14, 5, 12, 33, TimeSpan.Zero), null, 1);
    private static readonly CatchResponse Catch = new(Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e"), TripId, AnglerId,
        "Pike", 54.5m, 1.85m, "Reed bed", "On a spinner", new DateTimeOffset(2026, 6, 14, 6, 41, 18, TimeSpan.Zero));

    private readonly BffApiFactory _factory = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task GetTripDetail_Given_TripsAndCatchesAnswer_Then_ReturnsTheTripWithItsCatches()
    {
        // Arrange
        _factory.TripsApi.Setup(api => api.GetTripAsync(TripId, It.IsAny<CancellationToken>())).ReturnsAsync(Trip);
        _factory.CatchesApi.Setup(api => api.GetCatchesAsync(TripId, It.IsAny<CancellationToken>())).ReturnsAsync([Catch]);

        // Act
        var response = await GetTripDetailAsync(AnglerId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var detail = await response.Content.ReadFromJsonAsync<TripDetailResponse>(Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(Trip, detail?.Trip);
            Assert.Equal([Catch], detail?.Catches ?? []);
            Assert.False(detail?.CatchesUnavailable);
        });
    }

    [Fact]
    public async Task GetTripDetail_Given_ATrip_Then_AsksTripsAndCatchesAtTheSameTime()
    {
        // Arrange: each service answers only once the other has been asked too, so asking one after the other
        // never gets past the first answer.
        var tripsAsked = new TaskCompletionSource();
        var catchesAsked = new TaskCompletionSource();
        var timeout = TimeSpan.FromSeconds(5);
        _factory.TripsApi.Setup(api => api.GetTripAsync(TripId, It.IsAny<CancellationToken>())).Returns(async () =>
        {
            tripsAsked.SetResult();
            await catchesAsked.Task.WaitAsync(timeout);
            return Trip;
        });
        _factory.CatchesApi.Setup(api => api.GetCatchesAsync(TripId, It.IsAny<CancellationToken>())).Returns(async () =>
        {
            catchesAsked.SetResult();
            await tripsAsked.Task.WaitAsync(timeout);
            return [Catch];
        });

        // Act
        var response = await GetTripDetailAsync(AnglerId);

        // Assert
        var detail = await response.Content.ReadFromJsonAsync<TripDetailResponse>(Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal([Catch], detail?.Catches ?? []);
            Assert.False(detail?.CatchesUnavailable);
        });
    }

    [Fact]
    public async Task GetTripDetail_Given_NoAnglerHeader_Then_ReturnsStatus401()
    {
        // Act
        var response = await GetTripDetailAsync(anglerId: null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetTripDetail_Given_TripsDoesNotKnowTheTrip_Then_ReturnsStatus404()
    {
        // Arrange
        var notFound = await ApiFailureAsync(HttpStatusCode.NotFound);
        _factory.TripsApi.Setup(api => api.GetTripAsync(TripId, It.IsAny<CancellationToken>())).ThrowsAsync(notFound);
        _factory.CatchesApi.Setup(api => api.GetCatchesAsync(TripId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        // Act
        var response = await GetTripDetailAsync(AnglerId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        });
    }

    [Fact]
    public async Task GetTripDetail_Given_TripsCannotBeReached_Then_ReturnsStatus503()
    {
        // Arrange
        _factory.TripsApi.Setup(api => api.GetTripAsync(TripId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection refused"));
        _factory.CatchesApi.Setup(api => api.GetCatchesAsync(TripId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        // Act
        var response = await GetTripDetailAsync(AnglerId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        });
    }

    [Fact]
    public async Task GetTripDetail_Given_TripsAnswersWithAServerError_Then_ReturnsStatus503()
    {
        // Arrange
        var serverError = await ApiFailureAsync(HttpStatusCode.InternalServerError);
        _factory.TripsApi.Setup(api => api.GetTripAsync(TripId, It.IsAny<CancellationToken>())).ThrowsAsync(serverError);
        _factory.CatchesApi.Setup(api => api.GetCatchesAsync(TripId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        // Act
        var response = await GetTripDetailAsync(AnglerId);

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task GetTripDetail_Given_CatchesCannotBeReached_Then_ReturnsTheTripWithCatchesUnavailable()
    {
        // Arrange
        _factory.TripsApi.Setup(api => api.GetTripAsync(TripId, It.IsAny<CancellationToken>())).ReturnsAsync(Trip);
        _factory.CatchesApi.Setup(api => api.GetCatchesAsync(TripId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        // Act
        var response = await GetTripDetailAsync(AnglerId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(Ct);
        var detail = await response.Content.ReadFromJsonAsync<TripDetailResponse>(Ct);
        Assert.Multiple(() =>
        {
            Assert.Contains("\"catchesUnavailable\":true", body);
            Assert.Equal(Trip, detail?.Trip);
            Assert.Empty(detail?.Catches ?? [Catch]);
        });
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task GetTripDetail_Given_TripsRefusesTheAngler_Then_PassesTheStatusAndBodyThrough(HttpStatusCode status)
    {
        // Arrange
        const string problem = """{"status":4xx,"detail":"Refused by Trips."}""";
        var refusal = await ApiFailureAsync(status, problem);
        _factory.TripsApi.Setup(api => api.GetTripAsync(TripId, It.IsAny<CancellationToken>())).ThrowsAsync(refusal);
        _factory.CatchesApi.Setup(api => api.GetCatchesAsync(TripId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        // Act
        var response = await GetTripDetailAsync(AnglerId);

        // Assert
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(status, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(problem, body);
        });
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task GetTripDetail_Given_CatchesRefusesTheAngler_Then_PassesTheStatusAndBodyThrough(HttpStatusCode status)
    {
        // Arrange
        const string problem = """{"status":4xx,"detail":"Refused by Catches."}""";
        var refusal = await ApiFailureAsync(status, problem);
        _factory.TripsApi.Setup(api => api.GetTripAsync(TripId, It.IsAny<CancellationToken>())).ReturnsAsync(Trip);
        _factory.CatchesApi.Setup(api => api.GetCatchesAsync(TripId, It.IsAny<CancellationToken>())).ThrowsAsync(refusal);

        // Act
        var response = await GetTripDetailAsync(AnglerId);

        // Assert
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(status, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(problem, body);
        });
    }

    private async Task<HttpResponseMessage> GetTripDetailAsync(Guid? anglerId)
    {
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/views/trip-detail/{TripId}");
        if (anglerId is { } id) request.Headers.Add(AnglerHeader.Name, id.ToString());
        return await client.SendAsync(request, Ct);
    }

    // The exception Refit throws when a service answers with an error status.
    private static async Task<ApiException> ApiFailureAsync(HttpStatusCode status, string? problemJson = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "http://backend/api");
        var response = new HttpResponseMessage(status) { RequestMessage = request };
        if (problemJson is not null) response.Content = new StringContent(problemJson, System.Text.Encoding.UTF8, "application/problem+json");
        return await ApiException.Create(request, HttpMethod.Get, response, new RefitSettings());
    }
}
