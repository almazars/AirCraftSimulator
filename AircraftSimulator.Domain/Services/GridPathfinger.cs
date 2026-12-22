using System;
using System.Collections.Generic;
using System.Text;

using AircraftSimulator.Domain.Models;

namespace AircraftSimulator.Domain.Services;

public sealed class GridPathfinder
{
    private const double OrthogonalStepCost = 1.0;
    private const double DiagonalStepCost = 1.4142135623730951;

    private static readonly (int DeltaColumn, int DeltaRow)[] NeighborOffsets =
    {
        (-1,  0), (1,  0), (0, -1), (0,  1),
        (-1, -1), (1, -1), (-1, 1), (1,  1)
    };


    internal GridSegmentResult FindPath(
        TerrainMap map,
        Aircraft aircraft,
        GridPoint start,
        GridPoint goal)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(aircraft);

        if (!map.CanAircraftPass(aircraft, start) || !map.CanAircraftPass(aircraft, goal))
        {
            return GridSegmentResult.Unreachable();
        }

        var openSet = new PriorityQueue<GridPoint, double>();
        var cameFrom = new Dictionary<GridPoint, GridPoint>();
        var costFromStart = new Dictionary<GridPoint, double> { [start] = 0.0 };

        openSet.Enqueue(start, start.DistanceInCellsTo(goal));

        while (openSet.TryDequeue(out GridPoint current, out _))
        {
            if (current == goal)
            {
                double totalDistanceKm = costFromStart[current] * map.CellSizeKm;
                return ReconstructSegment(cameFrom, current, totalDistanceKm);
            }

            ExploreNeighbors(map, aircraft, current, goal, openSet, cameFrom, costFromStart);
        }

        return GridSegmentResult.Unreachable();
    }

    private static void ExploreNeighbors(
        TerrainMap map,
        Aircraft aircraft,
        GridPoint current,
        GridPoint goal,
        PriorityQueue<GridPoint, double> openSet,
        Dictionary<GridPoint, GridPoint> cameFrom,
        Dictionary<GridPoint, double> costFromStart)
    {
        foreach ((int deltaColumn, int deltaRow) in NeighborOffsets)
        {
            var neighbor = new GridPoint(current.Column + deltaColumn, current.Row + deltaRow);

            if (!CanStepTo(map, aircraft, current, neighbor))
            {
                continue;
            }

            double tentativeCost = costFromStart[current] + CalculateStepCost(current, neighbor);
            if (costFromStart.TryGetValue(neighbor, out double existingCost) && tentativeCost >= existingCost)
            {
                continue;
            }

            cameFrom[neighbor] = current;
            costFromStart[neighbor] = tentativeCost;
            double estimatedTotalCost = tentativeCost + neighbor.DistanceInCellsTo(goal);
            openSet.Enqueue(neighbor, estimatedTotalCost);
        }
    }

    private static bool CanStepTo(TerrainMap map, Aircraft aircraft, GridPoint from, GridPoint to)
    {
        if (!map.CanAircraftPass(aircraft, to))
        {
            return false;
        }

        bool isDiagonalMove = from.Column != to.Column && from.Row != to.Row;
        if (!isDiagonalMove)
        {
            return true;
        }

        var horizontalNeighbor = new GridPoint(to.Column, from.Row);
        var verticalNeighbor = new GridPoint(from.Column, to.Row);
        return map.CanAircraftPass(aircraft, horizontalNeighbor)
            || map.CanAircraftPass(aircraft, verticalNeighbor);
    }

    private static double CalculateStepCost(GridPoint from, GridPoint to)
    {
        bool isDiagonalMove = from.Column != to.Column && from.Row != to.Row;
        return isDiagonalMove ? DiagonalStepCost : OrthogonalStepCost;
    }

    private static GridSegmentResult ReconstructSegment(
        Dictionary<GridPoint, GridPoint> cameFrom,
        GridPoint end,
        double totalDistanceKm)
    {
        var path = new List<GridPoint> { end };
        GridPoint current = end;

        while (cameFrom.TryGetValue(current, out GridPoint previous))
        {
            path.Add(previous);
            current = previous;
        }

        path.Reverse();
        return GridSegmentResult.Reachable(path, totalDistanceKm);
    }
}