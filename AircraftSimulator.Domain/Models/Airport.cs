using System;
using System.Collections.Generic;
using System.Text;

namespace AircraftSimulator.Domain.Models;

public sealed class Airport
{
    private const double MinRunwayLengthMeters = 400.0;
    private const double MaxRunwayLengthMeters = 6000.0;
    private const double MinElevationMeters = -400.0;
    private const double MaxElevationMeters = 5500.0;

    public Airport(
        string name,
        GridPoint location,
        double runwayLengthMeters,
        double elevationMeters,
        bool hasRefueling = true)
    {
        ValidateParameters(name, runwayLengthMeters, elevationMeters);

        Name = name;
        Location = location;
        RunwayLengthMeters = runwayLengthMeters;
        ElevationMeters = elevationMeters;
        HasRefueling = hasRefueling;
    }

    public string Name { get; }
    public GridPoint Location { get; }
    public double RunwayLengthMeters { get; }
    public double ElevationMeters { get; }
    public bool HasRefueling { get; }

    public double CalculateDistanceKmTo(Airport destination, double cellSizeKm)
    {
        ArgumentNullException.ThrowIfNull(destination);

        if (cellSizeKm <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSizeKm), "Velikost buňky musí být kladná.");
        }

        return Location.DistanceInCellsTo(destination.Location) * cellSizeKm;
    }

    private static void ValidateParameters(string name, double runwayLengthMeters, double elevationMeters)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Název letiště nesmí být prázdný.", nameof(name));
        }

        if (runwayLengthMeters < MinRunwayLengthMeters || runwayLengthMeters > MaxRunwayLengthMeters)
        {
            throw new ArgumentOutOfRangeException(
                nameof(runwayLengthMeters),
                $"Délka ranveje musí být mezi {MinRunwayLengthMeters} a {MaxRunwayLengthMeters} metry.");
        }

        if (elevationMeters < MinElevationMeters || elevationMeters > MaxElevationMeters)
        {
            throw new ArgumentOutOfRangeException(
                nameof(elevationMeters),
                $"Nadmořská výška letiště musí být mezi {MinElevationMeters} a {MaxElevationMeters} metry.");
        }
    }
}