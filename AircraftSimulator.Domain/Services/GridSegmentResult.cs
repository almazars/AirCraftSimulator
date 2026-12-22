using System;
using System.Collections.Generic;
using System.Text;

using AircraftSimulator.Domain.Models;

namespace AircraftSimulator.Domain.Services;

internal sealed class GridSegmentResult
{
    private GridSegmentResult(bool isReachable, IReadOnlyList<GridPoint> waypoints, double distanceKm)
    {
        IsReachable = isReachable;
        Waypoints = waypoints;
        DistanceKm = distanceKm;
    }

    public bool IsReachable { get; }
    public IReadOnlyList<GridPoint> Waypoints { get; }
    public double DistanceKm { get; }

    public static GridSegmentResult Reachable(IReadOnlyList<GridPoint> waypoints, double distanceKm)
    {
        return new GridSegmentResult(isReachable: true, waypoints, distanceKm);
    }

    public static GridSegmentResult Unreachable()
    {
        return new GridSegmentResult(isReachable: false, Array.Empty<GridPoint>(), distanceKm: 0.0);
    }
}
