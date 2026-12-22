using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using AircraftSimulator.Domain.Exceptions;
using AircraftSimulator.Domain.Models;

namespace AircraftSimulator.Domain.Services;


public sealed class ScenarioJsonStorage
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly RoutePlanner _routePlanner;

    public ScenarioJsonStorage()
        : this(new RoutePlanner())
    {
    }

    public ScenarioJsonStorage(RoutePlanner routePlanner)
    {
        ArgumentNullException.ThrowIfNull(routePlanner);
        _routePlanner = routePlanner;
    }

    public void SaveToFile(string filePath, SimulationScenario scenario)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Cesta k souboru nemůže být prázdná.", nameof(filePath));
        }

        ArgumentNullException.ThrowIfNull(scenario);

        try
        {
            ScenarioDto dto = MapToDto(scenario);
            string json = JsonSerializer.Serialize(dto, SerializerOptions);
            File.WriteAllText(filePath, json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new ScenarioStorageException($"Nepodařilo se uložit scénář do souboru '{filePath}'.", ex);
        }
    }

    public SimulationScenario LoadFromFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Cesta k souboru nemůže být prázdná.", nameof(filePath));
        }

        try
        {
            string json = File.ReadAllText(filePath);
            ScenarioDto? dto = JsonSerializer.Deserialize<ScenarioDto>(json, SerializerOptions);

            if (dto is null)
            {
                throw new ScenarioStorageException("Soubor scénáře je prázdný nebo obsahuje null data.");
            }

            return MapFromDto(dto);
        }
        catch (ScenarioStorageException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            throw new ScenarioStorageException($"Nepodařilo se načíst scénář ze souboru '{filePath}'.", ex);
        }
    }

    private static ScenarioDto MapToDto(SimulationScenario scenario)
    {
        TerrainMap map = scenario.Map;
        var airports = map.Airports.Select(airport => new AirportDto(
            airport.Name,
            airport.Location.Column,
            airport.Location.Row,
            airport.RunwayLengthMeters,
            airport.ElevationMeters,
            airport.HasRefueling)).ToList();

        var flights = scenario.Flights.Select(flight => new FlightDto(
            flight.FlightCode,
            flight.Origin.Name,
            flight.Destination.Name,
            new AircraftDto(
                flight.Aircraft.GetType().Name,
                flight.Aircraft.ModelName,
                flight.Aircraft.MaxRangeKm,
                flight.Aircraft.CruiseSpeedKmh,
                flight.Aircraft.MaxAltitudeMeters,
                flight.Aircraft.RequiredRunwayMeters))).ToList();

        return new ScenarioDto(
            scenario.Name,
            scenario.Description,
            map.RegionName,
            map.CellSizeKm,
            map.Columns,
            map.Rows,
            FlattenElevations(map),
            airports,
            flights);
    }

    private SimulationScenario MapFromDto(ScenarioDto dto)
    {
        double[,] elevations = RestoreElevations(dto.Columns, dto.Rows, dto.Elevations);
        var airports = dto.Airports.Select(a => new Airport(
            a.Name,
            new GridPoint(a.Column, a.Row),
            a.RunwayLengthMeters,
            a.ElevationMeters,
            a.HasRefueling)).ToList();

        var map = new TerrainMap(dto.RegionName, dto.CellSizeKm, elevations, airports);
        var scenario = new SimulationScenario(dto.Name, dto.Description, map);

        foreach (FlightDto flightDto in dto.Flights)
        {
            Airport origin = FindAirportByName(airports, flightDto.OriginAirportName);
            Airport destination = FindAirportByName(airports, flightDto.DestinationAirportName);
            Aircraft aircraft = CreateAircraftFromDto(flightDto.Aircraft);
            RouteBuildResult route = _routePlanner.BuildRoute(map, aircraft, origin, destination);

            scenario.AddFlight(new ScheduledFlight(flightDto.FlightCode, aircraft, origin, destination, route));
        }

        return scenario;
    }

    private static double[] FlattenElevations(TerrainMap map)
    {
        double[] flat = new double[map.Columns * map.Rows];
        int index = 0;

        for (int col = 0; col < map.Columns; col++)
        {
            for (int row = 0; row < map.Rows; row++)
            {
                flat[index++] = map.GetElevationAt(new GridPoint(col, row));
            }
        }

        return flat;
    }

    private static double[,] RestoreElevations(int columns, int rows, double[] flat)
    {
        if (columns <= 0 || rows <= 0 || flat is null || flat.Length != columns * rows)
        {
            throw new ScenarioStorageException("Rozměry mřížky výšek neodpovídají délce dat výšek.");
        }

        double[,] grid = new double[columns, rows];
        int index = 0;

        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                grid[col, row] = flat[index++];
            }
        }

        return grid;
    }

    private static Airport FindAirportByName(List<Airport> airports, string name)
    {
        Airport? match = airports.FirstOrDefault(
            airport => airport.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        return match ?? throw new ScenarioStorageException($"Odkazované letiště '{name}' nebylo na mapě nalezeno.");
    }

    private static Aircraft CreateAircraftFromDto(AircraftDto dto)
    {
        return dto.TypeName switch
        {
            nameof(RegionalAircraft) => new RegionalAircraft(dto.ModelName),
            nameof(MediumHaulAircraft) => new MediumHaulAircraft(dto.ModelName),
            nameof(LongHaulAircraft) => new LongHaulAircraft(dto.ModelName),
            nameof(HighAltitudeCargoAircraft) => new HighAltitudeCargoAircraft(dto.ModelName),
            _ => throw new ScenarioStorageException($"Nepodporovaný typ letadla '{dto.TypeName}'.")
        };
    }

    private sealed record ScenarioDto(
        string Name,
        string Description,
        string RegionName,
        double CellSizeKm,
        int Columns,
        int Rows,
        double[] Elevations,
        List<AirportDto> Airports,
        List<FlightDto> Flights);

    private sealed record AirportDto(
        string Name,
        int Column,
        int Row,
        double RunwayLengthMeters,
        double ElevationMeters,
        bool HasRefueling);

    private sealed record AircraftDto(
        string TypeName,
        string ModelName,
        double MaxRangeKm,
        double CruiseSpeedKmh,
        double MaxAltitudeMeters,
        double RequiredRunwayMeters);

    private sealed record FlightDto(
        string FlightCode,
        string OriginAirportName,
        string DestinationAirportName,
        AircraftDto Aircraft);
}