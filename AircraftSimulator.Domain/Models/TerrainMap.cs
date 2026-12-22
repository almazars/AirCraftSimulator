using System;
using System.Collections.Generic;

namespace AircraftSimulator.Domain.Models;

public sealed class TerrainMap
{
    private const double MinCellSizeKm = 1.0;
    private const double MaxCellSizeKm = 500.0;
    private const double LowestTerrainMeters = -500.0;
    private const double HighestTerrainMeters = 9000.0;

    private readonly double[,] _elevationsMeters;
    private readonly List<Airport> _airports;

    public TerrainMap(
        string regionName,
        double cellSizeKm,
        double[,] elevationsMeters,
        IEnumerable<Airport> airports)
    {
        ValidateInputs(regionName, cellSizeKm, elevationsMeters, airports);

        RegionName = regionName;
        CellSizeKm = cellSizeKm;
        Columns = elevationsMeters.GetLength(0);
        Rows = elevationsMeters.GetLength(1);
        _elevationsMeters = CopyElevationGrid(elevationsMeters);
        _airports = airports.ToList();

        ValidateAirportsPlacement();
    }

    public string RegionName { get; }
    public double CellSizeKm { get; }
    public int Columns { get; }
    public int Rows { get; }
    public IReadOnlyList<Airport> Airports => _airports.AsReadOnly();

    public bool IsWithinBounds(GridPoint point)
    {
        return point.Column >= 0 && point.Column < Columns
            && point.Row >= 0 && point.Row < Rows;
    }

    public double GetElevationAt(GridPoint point)
    {
        EnsureWithinBounds(point);
        return _elevationsMeters[point.Column, point.Row];
    }

    public bool CanAircraftPass(Aircraft aircraft, GridPoint point)
    {
        ArgumentNullException.ThrowIfNull(aircraft);

        if (!IsWithinBounds(point))
        {
            return false;
        }

        double terrainHeight = _elevationsMeters[point.Column, point.Row];
        return aircraft.CanFlyOver(terrainHeight);
    }

    private void EnsureWithinBounds(GridPoint point)
    {
        if (!IsWithinBounds(point))
        {
            throw new ArgumentOutOfRangeException(
                nameof(point),
                $"Bod ({point.Column}, {point.Row}) je mimo hranice mapy ({Columns}x{Rows}).");
        }
    }

    private void ValidateAirportsPlacement()
    {
        foreach (Airport airport in _airports)
        {
            if (!IsWithinBounds(airport.Location))
            {
                throw new ArgumentException(
                    $"Letiště '{airport.Name}' je umístěno mimo hranice mapy.",
                    nameof(_airports));
            }
        }
    }

    private static double[,] CopyElevationGrid(double[,] source)
    {
        int cols = source.GetLength(0);
        int rows = source.GetLength(1);
        double[,] copy = new double[cols, rows];

        for (int col = 0; col < cols; col++)
        {
            for (int row = 0; row < rows; row++)
            {
                double value = source[col, row];
                if (value < LowestTerrainMeters || value > HighestTerrainMeters)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(source),
                        $"Nadmořská výška {value} m na souřadnicích ({col},{row}) je mimo reálné meze.");
                }

                copy[col, row] = value;
            }
        }

        return copy;
    }

    private static void ValidateInputs(
        string regionName,
        double cellSizeKm,
        double[,] elevationsMeters,
        IEnumerable<Airport> airports)
    {
        if (string.IsNullOrWhiteSpace(regionName))
        {
            throw new ArgumentException("Název regionu nesmí být prázdný.", nameof(regionName));
        }

        if (cellSizeKm < MinCellSizeKm || cellSizeKm > MaxCellSizeKm)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSizeKm), "Velikost buňky je mimo povolený rozsah.");
        }

        ArgumentNullException.ThrowIfNull(elevationsMeters);
        ArgumentNullException.ThrowIfNull(airports);

        if (elevationsMeters.GetLength(0) == 0 || elevationsMeters.GetLength(1) == 0)
        {
            throw new ArgumentException("Výšková mřížka nesmí být prázdná.", nameof(elevationsMeters));
        }
    }
}