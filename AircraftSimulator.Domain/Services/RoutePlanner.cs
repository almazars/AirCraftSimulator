using System;
using System.Collections.Generic;
using System.Text;

using AircraftSimulator.Domain.Models;

namespace AircraftSimulator.Domain.Services;


public sealed class RoutePlanner
{
    private readonly GridPathfinder _pathfinder;

    public RoutePlanner()
        : this(new GridPathfinder())
    {
    }

    public RoutePlanner(GridPathfinder pathfinder)
    {
        ArgumentNullException.ThrowIfNull(pathfinder);
        _pathfinder = pathfinder;
    }

    public RouteBuildResult BuildRoute(
        TerrainMap map,
        Aircraft aircraft,
        Airport origin,
        Airport destination)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(aircraft);
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(destination);

        if (origin == destination)
        {
            return RouteBuildResult.Failure("Letiště odletu a cílové letiště se musí lišit.");
        }

        if (!TryValidateRunways(aircraft, origin, destination, out string runwayFailureReason))
        {
            return RouteBuildResult.Failure(runwayFailureReason);
        }

        RouteBuildResult? directRoute = TryBuildDirectRoute(map, aircraft, origin, destination);
        if (directRoute is not null)
        {
            return directRoute;
        }

        return BuildRouteWithRefueling(map, aircraft, origin, destination);
    }

    private static bool TryValidateRunways(
        Aircraft aircraft,
        Airport origin,
        Airport destination,
        out string failureReason)
    {
        if (!aircraft.CanLandAt(origin))
        {
            failureReason = $"Letiště '{origin.Name}' ({origin.RunwayLengthMeters}m) je příliš krátké pro {aircraft.ModelName}.";
            return false;
        }

        if (!aircraft.CanLandAt(destination))
        {
            failureReason = $"Letiště '{destination.Name}' ({destination.RunwayLengthMeters}m) je příliš krátké pro {aircraft.ModelName}.";
            return false;
        }

        failureReason = string.Empty;
        return true;
    }

    private RouteBuildResult? TryBuildDirectRoute(
        TerrainMap map,
        Aircraft aircraft,
        Airport origin,
        Airport destination)
    {
        double straightDistanceKm = origin.CalculateDistanceKmTo(destination, map.CellSizeKm);
        if (!aircraft.HasEnoughRangeFor(straightDistanceKm))
        {
            return null;
        }

        GridSegmentResult directSegment = _pathfinder.FindPath(map, aircraft, origin.Location, destination.Location);
        if (directSegment.IsReachable && aircraft.HasEnoughRangeFor(directSegment.DistanceKm))
        {
            return RouteBuildResult.Success(
                directSegment.Waypoints,
                Array.Empty<Airport>(),
                directSegment.DistanceKm);
        }

        return null;
    }

    private RouteBuildResult BuildRouteWithRefueling(
        TerrainMap map,
        Aircraft aircraft,
        Airport origin,
        Airport destination)
    {
        List<Airport> candidateAirports = GetCandidateAirports(map, aircraft, origin, destination);
        var openSet = new PriorityQueue<Airport, double>();
        var bestDistanceKm = new Dictionary<Airport, double> { [origin] = 0.0 };
        var previousHop = new Dictionary<Airport, FlightLeg>();

        openSet.Enqueue(origin, 0.0);

        while (openSet.TryDequeue(out Airport current, out double currentDistance))
        {
            if (current == destination)
            {
                return ReconstructFullRoute(origin, destination, previousHop, currentDistance);
            }

            if (currentDistance > bestDistanceKm[current])
            {
                continue;
            }

            ExpandAirportConnections(
                map, aircraft, current, candidateAirports, openSet, bestDistanceKm, previousHop);
        }

        return RouteBuildResult.Failure(
            $"Nebyla nalezena platná trasa z '{origin.Name}' do '{destination.Name}' kvůli terénu nebo limitům paliva.");
    }

    private static List<Airport> GetCandidateAirports(
        TerrainMap map,
        Aircraft aircraft,
        Airport origin,
        Airport destination)
    {
        return map.Airports
            .Where(airport => airport == origin
                || airport == destination
                || (airport.HasRefueling && aircraft.CanLandAt(airport)))
            .ToList();
    }

    private void ExpandAirportConnections(
        TerrainMap map,
        Aircraft aircraft,
        Airport current,
        List<Airport> candidates,
        PriorityQueue<Airport, double> openSet,
        Dictionary<Airport, double> bestDistanceKm,
        Dictionary<Airport, FlightLeg> previousHop)
    {
        foreach (Airport next in candidates)
        {
            if (next == current)
            {
                continue;
            }

            double straightDistanceKm = current.CalculateDistanceKmTo(next, map.CellSizeKm);
            if (!aircraft.HasEnoughRangeFor(straightDistanceKm))
            {
                continue;
            }

            GridSegmentResult segment = _pathfinder.FindPath(map, aircraft, current.Location, next.Location);
            if (!segment.IsReachable || !aircraft.HasEnoughRangeFor(segment.DistanceKm))
            {
                continue;
            }

            double candidateTotalDistance = bestDistanceKm[current] + segment.DistanceKm;
            if (bestDistanceKm.TryGetValue(next, out double knownDistance) && candidateTotalDistance >= knownDistance)
            {
                continue;
            }

            bestDistanceKm[next] = candidateTotalDistance;
            previousHop[next] = new FlightLeg(current, segment.Waypoints);
            openSet.Enqueue(next, candidateTotalDistance);
        }
    }

    private static RouteBuildResult ReconstructFullRoute(
        Airport origin,
        Airport destination,
        Dictionary<Airport, FlightLeg> previousHop,
        double totalDistanceKm)
    {
        var legs = new List<FlightLeg>();
        var stopovers = new List<Airport>();
        Airport cursor = destination;

        while (cursor != origin)
        {
            FlightLeg leg = previousHop[cursor];
            legs.Add(leg);

            if (leg.DepartureAirport != origin)
            {
                stopovers.Add(leg.DepartureAirport);
            }

            cursor = leg.DepartureAirport;
        }

        legs.Reverse();
        stopovers.Reverse();

        List<GridPoint> fullWaypoints = CombineSegmentWaypoints(legs);
        return RouteBuildResult.Success(fullWaypoints, stopovers, totalDistanceKm);
    }

    private static List<GridPoint> CombineSegmentWaypoints(List<FlightLeg> legs)
    {
        var combined = new List<GridPoint>();

        for (int i = 0; i < legs.Count; i++)
        {
            IReadOnlyList<GridPoint> segmentPoints = legs[i].Waypoints;
            int startIndex = i == 0 ? 0 : 1;

            for (int j = startIndex; j < segmentPoints.Count; j++)
            {
                combined.Add(segmentPoints[j]);
            }
        }

        return combined;
    }

    private readonly record struct FlightLeg(
        Airport DepartureAirport,
        IReadOnlyList<GridPoint> Waypoints);
}