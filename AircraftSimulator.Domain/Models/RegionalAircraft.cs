using System;
using System.Collections.Generic;
using System.Text;

namespace AircraftSimulator.Domain.Models;

public sealed class RegionalAircraft : Aircraft
{
    private const string DefaultCategory = "Regional Turboprop";
    private const double DefaultRangeKm = 1500.0;
    private const double DefaultSpeedKmh = 520.0;
    private const double DefaultCeilingMeters = 7600.0;
    private const double DefaultRunwayMeters = 1100.0;

    public RegionalAircraft(string modelName)
        : base(modelName, DefaultCategory, DefaultRangeKm, DefaultSpeedKmh, DefaultCeilingMeters, DefaultRunwayMeters)
    {
    }
}