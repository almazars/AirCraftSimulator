using System;
using System.Collections.Generic;
using System.Text;
using AircraftSimulator.Domain.Models;
using AircraftSimulator.Domain.Services;
using Xunit;

namespace AircraftSimulator.Tests;

public sealed class RoutePlannerTests
{
    private const double PlainElevationMeters = 300.0;
    private const double HighMountainMeters = 8000.0;
    private const double StandardRunwayMeters = 3200.0;

    private readonly RoutePlanner _planner = new();

    [Fact]
    public void BuildRoute_FlatTerrainWithinRange_BuildsDirectNonStopRoute()
    {
        TerrainMap map = CreateFlatMap(columns: 10, rows: 10, cellSizeKm: 50.0, out List<Airport> airports);
        var origin = new Airport("Alpha", new GridPoint(1, 1), StandardRunwayMeters, PlainElevationMeters);
        var destination = new Airport("Beta", new GridPoint(6, 1), StandardRunwayMeters, PlainElevationMeters);
        map = new TerrainMap("FlatTest", 50.0, CreateElevationGrid(10, 10, PlainElevationMeters), new[] { origin, destination });

        var aircraft = new RegionalAircraft("ATR 72-600");

        RouteBuildResult result = _planner.BuildRoute(map, aircraft, origin, destination);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.StopoverAirports);
        Assert.Equal(250.0, result.TotalDistanceKm, precision: 1);
    }

    [Fact]
    public void BuildRoute_SameOriginAndDestination_ReturnsFailureResult()
    {
        var airport = new Airport("Hub", new GridPoint(2, 2), StandardRunwayMeters, PlainElevationMeters);
        var map = new TerrainMap("Test", 50.0, CreateElevationGrid(6, 6, PlainElevationMeters), new[] { airport });
        var aircraft = new RegionalAircraft("ATR 72-600");

        RouteBuildResult result = _planner.BuildRoute(map, aircraft, airport, airport);

        Assert.False(result.IsSuccess);
        Assert.Contains("different", result.FailureReason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BuildRoute_MountainBlockingDirectLine_RegionalDetoursWhileHighAltitudeCrossesDirectly()
    {
        double[,] elevations = CreateElevationGrid(columns: 10, rows: 10, PlainElevationMeters);
        for (int row = 2; row < 10; row++)
        {
            elevations[5, row] = HighMountainMeters;
        }

        var westAirport = new Airport("West", new GridPoint(2, 6), StandardRunwayMeters, PlainElevationMeters);
        var eastAirport = new Airport("East", new GridPoint(8, 6), StandardRunwayMeters, PlainElevationMeters);
        var map = new TerrainMap("MountainPass", cellSizeKm: 60.0, elevations, new[] { westAirport, eastAirport });

        var regional = new RegionalAircraft("Dash 8");
        var highAltitudeCargo = new HighAltitudeCargoAircraft("An-124 High-Alt");

        RouteBuildResult detourRoute = _planner.BuildRoute(map, regional, westAirport, eastAirport);
        RouteBuildResult directHighRoute = _planner.BuildRoute(map, highAltitudeCargo, westAirport, eastAirport);

        Assert.True(detourRoute.IsSuccess);
        Assert.True(directHighRoute.IsSuccess);
        Assert.True(detourRoute.TotalDistanceKm > directHighRoute.TotalDistanceKm);
        Assert.DoesNotContain(detourRoute.Waypoints, point => point.Column == 5 && point.Row >= 2);
    }

    [Fact]
    public void BuildRoute_CompleteMountainWall_ReturnsFailureForLowCeilingAircraft()
    {
        double[,] elevations = CreateElevationGrid(columns: 8, rows: 8, PlainElevationMeters);
        for (int row = 0; row < 8; row++)
        {
            elevations[4, row] = HighMountainMeters;
        }

        var origin = new Airport("West", new GridPoint(1, 3), StandardRunwayMeters, PlainElevationMeters);
        var destination = new Airport("East", new GridPoint(6, 3), StandardRunwayMeters, PlainElevationMeters);
        var map = new TerrainMap("ImpassableWall", cellSizeKm: 50.0, elevations, new[] { origin, destination });
        var regional = new RegionalAircraft("ATR 72-600");

        RouteBuildResult result = _planner.BuildRoute(map, regional, origin, destination);

        Assert.False(result.IsSuccess);
        Assert.Empty(result.Waypoints);
    }

    [Fact]
    public void BuildRoute_DistanceExceedsRange_SelectsValidRefuelingStopover()
    {
        double[,] elevations = CreateElevationGrid(columns: 22, rows: 6, PlainElevationMeters);

        var origin = new Airport("Start", new GridPoint(0, 2), StandardRunwayMeters, PlainElevationMeters);
        var noFuelStop = new Airport("NoFuel", new GridPoint(10, 1), StandardRunwayMeters, PlainElevationMeters, hasRefueling: false);
        var validFuelStop = new Airport("RefuelHub", new GridPoint(10, 3), StandardRunwayMeters, PlainElevationMeters, hasRefueling: true);
        var destination = new Airport("Finish", new GridPoint(20, 2), StandardRunwayMeters, PlainElevationMeters);

        var map = new TerrainMap(
            "RefuelTest",
            cellSizeKm: 100.0,
            elevations,
            new[] { origin, noFuelStop, validFuelStop, destination });

        var regional = new RegionalAircraft("ATR 72-600");

        RouteBuildResult result = _planner.BuildRoute(map, regional, origin, destination);

        Assert.True(result.IsSuccess);
        Assert.Single(result.StopoverAirports);
        Assert.Equal("RefuelHub", result.StopoverAirports[0].Name);
    }

    private static TerrainMap CreateFlatMap(int columns, int rows, double cellSizeKm, out List<Airport> airports)
    {
        airports = new List<Airport>();
        return new TerrainMap("EmptyFlat", cellSizeKm, CreateElevationGrid(columns, rows, PlainElevationMeters), airports);
    }

    private static double[,] CreateElevationGrid(int columns, int rows, double elevationMeters)
    {
        double[,] grid = new double[columns, rows];
        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                grid[col, row] = elevationMeters;
            }
        }

        return grid;
    }
}