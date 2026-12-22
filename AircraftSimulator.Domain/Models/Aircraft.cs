using System;

namespace AircraftSimulator.Domain.Models;

public abstract class Aircraft
{
    private const double SafetyAltitudeMarginMeters = 300.0;
    private const double ReserveFuelRatio = 0.10;
    private const double ClimbAndDescentOverheadHours = 0.35;

    protected Aircraft(
        string modelName,
        string categoryName,
        double maxRangeKm,
        double cruiseSpeedKmh,
        double maxAltitudeMeters,
        double requiredRunwayMeters)
    {
        ValidateParameters(modelName, categoryName, maxRangeKm, cruiseSpeedKmh, maxAltitudeMeters, requiredRunwayMeters);

        ModelName = modelName;
        CategoryName = categoryName;
        MaxRangeKm = maxRangeKm;
        CruiseSpeedKmh = cruiseSpeedKmh;
        MaxAltitudeMeters = maxAltitudeMeters;
        RequiredRunwayMeters = requiredRunwayMeters;
    }

    public string ModelName { get; }
    public string CategoryName { get; }
    public double MaxRangeKm { get; }
    public double CruiseSpeedKmh { get; }
    public double MaxAltitudeMeters { get; }
    public double RequiredRunwayMeters { get; }

    public bool CanLandAt(Airport airport)
    {
        ArgumentNullException.ThrowIfNull(airport);
        return airport.RunwayLengthMeters >= RequiredRunwayMeters;
    }

    public bool CanFlyOver(double terrainElevationMeters)
    {
        return MaxAltitudeMeters >= terrainElevationMeters + SafetyAltitudeMarginMeters;
    }

    public bool HasEnoughRangeFor(double distanceKm)
    {
        if (distanceKm < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(distanceKm), "Vzdálenost nesmí být záporná.");
        }

        double effectiveRangeKm = MaxRangeKm * (1.0 - ReserveFuelRatio);
        return distanceKm <= effectiveRangeKm;
    }

    public double EstimateFlightTimeHours(double distanceKm, int stopoverCount = 0)
    {
        if (distanceKm < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(distanceKm), "Vzdálenost nesmí být záporná.");
        }

        if (stopoverCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stopoverCount), "Počet mezipřistání nesmí být záporný.");
        }

        int totalSegments = stopoverCount + 1;
        return (distanceKm / CruiseSpeedKmh) + (totalSegments * ClimbAndDescentOverheadHours);
    }

    private static void ValidateParameters(
        string modelName,
        string categoryName,
        double maxRangeKm,
        double cruiseSpeedKmh,
        double maxAltitudeMeters,
        double requiredRunwayMeters)
    {
        if (string.IsNullOrWhiteSpace(modelName))
        {
            throw new ArgumentException("Název modelu letadla nesmí být prázdný.", nameof(modelName));
        }

        if (string.IsNullOrWhiteSpace(categoryName))
        {
            throw new ArgumentException("Název kategorie letadla nesmí být prázdný.", nameof(categoryName));
        }

        if (maxRangeKm <= 0 || cruiseSpeedKmh <= 0 || maxAltitudeMeters <= 0 || requiredRunwayMeters <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRangeKm), "Výkonnostní parametry letadla musí být kladné.");
        }
    }
}