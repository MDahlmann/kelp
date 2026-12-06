using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Trips.Infrastructure.Trips;

public class GetAnglerTripsQueryHandler : IQueryHandler<GetAnglerTripsQuery, List<TripResponse>>
{
    private readonly TripsDbContext _db;

    public GetAnglerTripsQueryHandler(TripsDbContext db)
    {
        _db = db;
    }

    public async Task<List<TripResponse>> HandleAsync(GetAnglerTripsQuery query)
        => await _db.Trips
            .AsNoTracking()
            .Where(t => t.AnglerId == query.AnglerId)
            .OrderByDescending(t => t.StartedAt)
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
            .ToListAsync();
}
