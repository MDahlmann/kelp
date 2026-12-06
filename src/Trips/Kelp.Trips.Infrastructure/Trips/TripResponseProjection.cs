using System.Linq.Expressions;
using Kelp.Trips.Contracts.Models.TripModels;
using Kelp.Trips.Domain.Trips;

namespace Kelp.Trips.Infrastructure.Trips;

/// <summary>How a Trip reads as a <see cref="TripResponse"/>, shared by the queries that return one.</summary>
public static class TripResponseProjection
{
    /// <summary>An expression EF translates into the query, so only the columns it needs are read.</summary>
    public static readonly Expression<Func<Trip, TripResponse>> FromTrip = t => new TripResponse(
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
                t.Conditions.ObservedAt));
}
