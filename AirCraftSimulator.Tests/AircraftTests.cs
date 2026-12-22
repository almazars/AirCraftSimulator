using System;
using System.Collections.Generic;
using System.Text;
using AircraftSimulator.Domain.Models;
using Xunit;

namespace AircraftSimulator.Tests;

public sealed class AircraftTests
{
    private const double ShortRunwayMeters = 1200.0;
    private const double LongRunwayMeters = 3500.0;
    private const double HimalayanMountainMeters = 8200.0;

    [Fact]
    public void CanLandAt_ShortRunwayForLongHaulAircraft_ReturnsFalse()
    {
        var longHaul = new LongHaulAircraft("Boeing 777-300ER");
        var smallAirport = new Airport("Lukla", new GridPoint(1, 1), ShortRunwayMeters, elevationMeters: 2800.0);

        bool canLand = longHaul.CanLandAt(smallAirport);

        Assert.False(canLand);
    }

    [Fact]
    public void CanLandAt_LongRunwayForLongHaulAircraft_ReturnsTrue()
    {
        var longHaul = new LongHaulAircraft("Boeing 777-300ER");
        var hubAirport = new Airport("Frankfurt", new GridPoint(5, 5), LongRunwayMeters, elevationMeters: 111.0);

        bool canLand = longHaul.CanLandAt(hubAirport);

        Assert.True(canLand);
    }

    [Fact]
    public void CanFlyOver_PeakExceedsCeilingWithSafetyMargin_ReturnsFalseForRegionalAircraft()
    {
        var regional = new RegionalAircraft("ATR 72-600");

        bool canCrossPeak = regional.CanFlyOver(HimalayanMountainMeters);

        Assert.False(canCrossPeak);
    }

    [Fact]
    public void CanFlyOver_PeakWithinCeiling_ReturnsTrueForHighAltitudeCargo()
    {
        var highAltitudeCargo = new HighAltitudeCargoAircraft("Boeing 747-8F");

        bool canCrossPeak = highAltitudeCargo.CanFlyOver(HimalayanMountainMeters);

        Assert.True(canCrossPeak);
    }

    [Fact]
    public void HasEnoughRangeFor_DistanceExceedsEffectiveRangeWithReserve_ReturnsFalse()
    {
        var regional = new RegionalAircraft("ATR 72-600");
        const double distanceRequiringReserveKm = 1400.0;

        bool hasRange = regional.HasEnoughRangeFor(distanceRequiringReserveKm);

        Assert.False(hasRange);
    }

    [Fact]
    public void EstimateFlightTimeHours_WithOneStopover_IncludesClimbAndDescentOverhead()
    {
        var mediumHaul = new MediumHaulAircraft("Airbus A320neo"); 
        const double distanceKm = 840.0;
        const int stopoverCount = 1;

        double estimatedHours = mediumHaul.EstimateFlightTimeHours(distanceKm, stopoverCount);

        Assert.Equal(1.70, estimatedHours, precision: 2);
    }
}