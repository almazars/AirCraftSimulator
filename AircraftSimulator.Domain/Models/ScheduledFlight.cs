using System;
using System.Collections.Generic;
using System.Text;

namespace AircraftSimulator.Domain.Models;

public sealed class ScheduledFlight
{
    public ScheduledFlight(
        string flightCode,
        Aircraft aircraft,
        Airport origin,
        Airport destination,
        RouteBuildResult routeResult)
    {
        if (string.IsNullOrWhiteSpace(flightCode))
        {
            throw new ArgumentException("Kód letu nesmí být prázdný.", nameof(flightCode));
        }

        ArgumentNullException.ThrowIfNull(aircraft);
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(routeResult);

        FlightCode = flightCode;
        Aircraft = aircraft;
        Origin = origin;
        Destination = destination;
        RouteResult = routeResult;
    }

    public string FlightCode { get; }
    public Aircraft Aircraft { get; }
    public Airport Origin { get; }
    public Airport Destination { get; }
    public RouteBuildResult RouteResult { get; }

    public double GetEstimatedDurationHours()
    {
        if (!RouteResult.IsSuccess)
        {
            return 0.0;
        }

        return Aircraft.EstimateFlightTimeHours(
            RouteResult.TotalDistanceKm,
            RouteResult.StopoverAirports.Count);
    }
}