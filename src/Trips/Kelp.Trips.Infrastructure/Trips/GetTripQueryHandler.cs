using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Trips.Infrastructure.Trips;

public class GetTripQueryHandler : IQueryHandler<GetTripQuery, TripResponse>
{
    private readonly TripsDbContext _db;

    public GetTripQueryHandler(TripsDbContext db)
    {
        _db = db;
    }

    public async Task<TripResponse> HandleAsync(GetTripQuery query)
    {
        var trip = await _db.Trips
            .AsNoTracking()
            .Where(t => t.Id == query.Id)
            .Select(t => new TripResponse(
                t.Id,
                t.AnglerId,
                t.SpotName,
                t.StartedAt,
                t.FinishedAt,
                t.CountedCatches.Count(),
                t.Conditions == null
                    ? null
                    : new ConditionsResponse(
                        t.Conditions.TemperatureC,
                        t.Conditions.WindSpeedMs,
                        t.Conditions.WindDirectionDeg,
                        t.Conditions.WeatherCode,
                        t.Conditions.ObservedAt)))
            .SingleOrDefaultAsync();

        return trip ?? throw new KeyNotFoundException($"Trip {query.Id} was not found.");
    }
}
