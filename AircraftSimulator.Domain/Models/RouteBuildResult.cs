using System;
using System.Collections.Generic;
using System.Text;

namespace AircraftSimulator.Domain.Models;

public sealed class RouteBuildResult
{
    private RouteBuildResult(
        bool isSuccess,
        IReadOnlyList<GridPoint> waypoints,
        IReadOnlyList<Airport> stopoverAirports,
        double totalDistanceKm,
        string failureReason)
    {
        IsSuccess = isSuccess;
        Waypoints = waypoints;
        StopoverAirports = stopoverAirports;
        TotalDistanceKm = totalDistanceKm;
        FailureReason = failureReason;
    }

    public bool IsSuccess { get; }
    public IReadOnlyList<GridPoint> Waypoints { get; }
    public IReadOnlyList<Airport> StopoverAirports { get; }
    public double TotalDistanceKm { get; }
    public string FailureReason { get; }

    public static RouteBuildResult Success(
        IReadOnlyList<GridPoint> waypoints,
        IReadOnlyList<Airport> stopoverAirports,
        double totalDistanceKm)
    {
        ArgumentNullException.ThrowIfNull(waypoints);
        ArgumentNullException.ThrowIfNull(stopoverAirports);

        if (waypoints.Count == 0)
        {
            throw new ArgumentException("Úspěšná trasa musí obsahovat alespoň jeden traťový bod.", nameof(waypoints));
        }

        if (totalDistanceKm < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalDistanceKm), "Celková vzdálenost nesmí být záporná.");
        }

        return new RouteBuildResult(
            isSuccess: true,
            waypoints: waypoints.ToList().AsReadOnly(),
            stopoverAirports: stopoverAirports.ToList().AsReadOnly(),
            totalDistanceKm: totalDistanceKm,
            failureReason: string.Empty);
    }

    public static RouteBuildResult Failure(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Důvod selhání musí být uveden.", nameof(reason));
        }

        return new RouteBuildResult(
            isSuccess: false,
            waypoints: Array.Empty<GridPoint>(),
            stopoverAirports: Array.Empty<Airport>(),
            totalDistanceKm: 0.0,
            failureReason: reason);
    }
}