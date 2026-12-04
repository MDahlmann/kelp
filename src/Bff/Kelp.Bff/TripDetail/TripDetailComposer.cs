using System.Net;
using Kelp.Bff.RefitInterfaces;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Trips.Contracts.Models.TripModels;
using Refit;

namespace Kelp.Bff.TripDetail;

/// <summary>
/// Builds Trip Detail from Trips and Catches, asked at the same time. Trips decides whether there is anything to
/// show: its <c>404</c> is a <c>404</c> and no answer is a <c>503</c>. A failing Catches only flags the Catches as
/// unavailable. A <c>401</c> or <c>403</c> from either is passed through as it came.
/// </summary>
public class TripDetailComposer
{
    private const string TripNotFoundMessage = "The Trip doesn't exist.";
    private const string TripsUnavailableMessage = "Trips could not be reached, so the Trip can't be shown.";

    private readonly ITripsApi _tripsApi;
    private readonly ICatchesApi _catchesApi;

    public TripDetailComposer(ITripsApi tripsApi, ICatchesApi catchesApi)
    {
        _tripsApi = tripsApi;
        _catchesApi = catchesApi;
    }

    public async Task<IResult> ComposeAsync(Guid tripId, CancellationToken cancellationToken)
    {
        var tripTask = _tripsApi.GetTripAsync(tripId, cancellationToken);
        // Started before Trips is awaited, and it handles every failure itself, so a Trips failure leaves nothing
        // unobserved behind it.
        var catchesTask = AwaitCatchesAsync(_catchesApi.GetCatchesAsync(tripId, cancellationToken), cancellationToken);

        TripResponse trip;
        try
        {
            trip = await tripTask;
        }
        catch (ApiException ex) when (IsRefusal(ex))
        {
            return PassThrough(ex);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, detail: TripNotFoundMessage);
        }
        // Any other answer, or none at all (the sidecar or Trips down, the resilience handler's timeout or open
        // circuit, a body that won't deserialise), means there is no Trip to show. Only the caller giving up is
        // left to escape.
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, detail: TripsUnavailableMessage);
        }

        var (catches, catchesFailure) = await catchesTask;
        if (catchesFailure is not null) return catchesFailure;

        return Results.Ok(catches is null
            ? new TripDetailResponse(trip, [], CatchesUnavailable: true)
            : new TripDetailResponse(trip, catches, CatchesUnavailable: false));
    }

    // Catches is null when Catches couldn't answer: the Trip is still worth showing without them.
    private static async Task<(List<CatchResponse>? Catches, IResult? Failure)> AwaitCatchesAsync(
        Task<List<CatchResponse>> catchesTask, CancellationToken cancellationToken)
    {
        try
        {
            return (await catchesTask, null);
        }
        catch (ApiException ex) when (IsRefusal(ex))
        {
            return (null, PassThrough(ex));
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, null);
        }
    }

    private static bool IsRefusal(ApiException ex)
        => ex.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;

    // The service's own status and problem details, unchanged.
    private static IResult PassThrough(ApiException ex)
        => ex.Content is { } content
            ? Results.Content(content, ex.ContentHeaders?.ContentType?.ToString(), statusCode: (int)ex.StatusCode)
            : Results.StatusCode((int)ex.StatusCode);
}
