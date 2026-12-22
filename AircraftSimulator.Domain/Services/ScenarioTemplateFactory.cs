using System;
using System.Collections.Generic;
using System.Text;
using AircraftSimulator.Domain.Models;

namespace AircraftSimulator.Domain.Services;

public sealed class ScenarioTemplateFactory
{
    private const double FlatLandElevationMeters = 250.0;
    private const double AlpineBorderElevationMeters = 2800.0;
    private const double HimalayanPlateauMeters = 1400.0;
    private const double HimalayanPeakMeters = 8200.0;
    private const double UsaPlainsElevationMeters = 300.0;
    private const double RockyMountainsMeters = 3600.0;

    private readonly RoutePlanner _routePlanner;

    public ScenarioTemplateFactory()
        : this(new RoutePlanner())
    {
    }

    public ScenarioTemplateFactory(RoutePlanner routePlanner)
    {
        ArgumentNullException.ThrowIfNull(routePlanner);
        _routePlanner = routePlanner;
    }

    public IReadOnlyList<SimulationScenario> CreateAllTemplates()
    {
        return new[]
        {
            CreateGermanyScenario(),
            CreateHimalayasScenario(),
            CreateUsaScenario()
        };
    }

    public SimulationScenario CreateGermanyScenario()
    {
        const int columns = 20;
        const int rows = 16;
        const double cellSizeKm = 45.0;

        double[,] elevations = CreateFilledGrid(columns, rows, FlatLandElevationMeters);
        FillRegion(elevations, startCol: 0, endCol: 19, startRow: 14, endRow: 15, AlpineBorderElevationMeters);

        var hamburg = new Airport("Hamburg", new GridPoint(9, 2), runwayLengthMeters: 3200, elevationMeters: 16);
        var berlin = new Airport("Berlin", new GridPoint(15, 5), runwayLengthMeters: 3600, elevationMeters: 38);
        var cologne = new Airport("Cologne", new GridPoint(4, 8), runwayLengthMeters: 2800, elevationMeters: 92);
        var frankfurt = new Airport("Frankfurt", new GridPoint(7, 10), runwayLengthMeters: 4000, elevationMeters: 111);
        var munich = new Airport("Munich", new GridPoint(12, 13), runwayLengthMeters: 4000, elevationMeters: 453);

        var map = new TerrainMap("Germany", cellSizeKm, elevations, new[] { hamburg, berlin, cologne, frankfurt, munich });
        var scenario = new SimulationScenario(
            "Germany",
            "Hustá síť evropského hubu s krátkými až středními trasami a jižním alpským okrajem.",
            map);

        AddPlannedFlight(scenario, "LH-101", new RegionalAircraft("ATR 72-600"), hamburg, frankfurt);
        AddPlannedFlight(scenario, "LH-204", new MediumHaulAircraft("Airbus A320neo"), berlin, munich);
        AddPlannedFlight(scenario, "EW-315", new RegionalAircraft("Dash 8 Q400"), cologne, berlin);

        return scenario;
    }

    public SimulationScenario CreateHimalayasScenario()
    {
        const int columns = 22;
        const int rows = 14;
        const double cellSizeKm = 80.0;

        double[,] elevations = CreateFilledGrid(columns, rows, HimalayanPlateauMeters);
        FillRegion(elevations, startCol: 8, endCol: 14, startRow: 3, endRow: 10, HimalayanPeakMeters);

        var newDelhi = new Airport("New Delhi", new GridPoint(3, 9), runwayLengthMeters: 3800, elevationMeters: 237);
        var kathmandu = new Airport("Kathmandu", new GridPoint(7, 8), runwayLengthMeters: 3050, elevationMeters: 1338);
        var lukla = new Airport("Lukla", new GridPoint(10, 11), runwayLengthMeters: 1200, elevationMeters: 2845);
        var lhasa = new Airport("Lhasa", new GridPoint(13, 2), runwayLengthMeters: 4000, elevationMeters: 3570);
        var chengdu = new Airport("Chengdu", new GridPoint(19, 6), runwayLengthMeters: 3600, elevationMeters: 495);

        var map = new TerrainMap("Himalayas", cellSizeKm, elevations, new[] { newDelhi, kathmandu, lukla, lhasa, chengdu });
        var scenario = new SimulationScenario(
            "Himalayas",
            "Extrémní horský terén: vysokohorský náklad překračuje špičky, zatímco regionální letadla se vyhýbají údolím.",
            map);

        AddPlannedFlight(scenario, "HM-501", new HighAltitudeCargoAircraft("Boeing 747-8F High-Alt"), kathmandu, lhasa);
        AddPlannedFlight(scenario, "HM-302", new RegionalAircraft("Twin Otter Regional"), newDelhi, lukla);
        AddPlannedFlight(scenario, "CA-810", new HighAltitudeCargoAircraft("Antonov An-124 High-Alt"), lhasa, chengdu);

        return scenario;
    }

    public SimulationScenario CreateUsaScenario()
    {
        const int columns = 24;
        const int rows = 14;
        const double cellSizeKm = 210.0;

        double[,] elevations = CreateFilledGrid(columns, rows, UsaPlainsElevationMeters);
        FillRegion(elevations, startCol: 5, endCol: 8, startRow: 2, endRow: 11, RockyMountainsMeters);

        var losAngeles = new Airport("Los Angeles", new GridPoint(2, 9), runwayLengthMeters: 3700, elevationMeters: 38);
        var denver = new Airport("Denver", new GridPoint(7, 6), runwayLengthMeters: 4800, elevationMeters: 1655);
        var kansasCity = new Airport("Kansas City", new GridPoint(11, 6), runwayLengthMeters: 3200, elevationMeters: 312);
        var chicago = new Airport("Chicago", new GridPoint(15, 4), runwayLengthMeters: 3900, elevationMeters: 205);
        var newYork = new Airport("New York", new GridPoint(21, 5), runwayLengthMeters: 4400, elevationMeters: 4);

        var map = new TerrainMap("USA", cellSizeKm, elevations, new[] { losAngeles, denver, kansasCity, chicago, newYork });
        var scenario = new SimulationScenario(
            "USA",
            "Transkontinentální vzdálenosti porovnávají nezastavující se široká letadla s vícezastávkami regionálních letů.",
            map);

        AddPlannedFlight(scenario, "AA-001", new LongHaulAircraft("Boeing 777-300ER"), losAngeles, newYork);
        AddPlannedFlight(scenario, "UA-412", new RegionalAircraft("Embraer E175"), losAngeles, chicago);
        AddPlannedFlight(scenario, "DL-220", new MediumHaulAircraft("Boeing 737 MAX 8"), denver, newYork);

        return scenario;
    }

    private void AddPlannedFlight(
        SimulationScenario scenario,
        string flightCode,
        Aircraft aircraft,
        Airport origin,
        Airport destination)
    {
        RouteBuildResult route = _routePlanner.BuildRoute(scenario.Map, aircraft, origin, destination);
        var flight = new ScheduledFlight(flightCode, aircraft, origin, destination, route);
        scenario.AddFlight(flight);
    }

    private static double[,] CreateFilledGrid(int columns, int rows, double defaultElevationMeters)
    {
        double[,] grid = new double[columns, rows];

        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                grid[col, row] = defaultElevationMeters;
            }
        }

        return grid;
    }

    private static void FillRegion(
        double[,] grid,
        int startCol,
        int endCol,
        int startRow,
        int endRow,
        double elevationMeters)
    {
        for (int col = startCol; col <= endCol; col++)
        {
            for (int row = startRow; row <= endRow; row++)
            {
                grid[col, row] = elevationMeters;
            }
        }
    }
}
