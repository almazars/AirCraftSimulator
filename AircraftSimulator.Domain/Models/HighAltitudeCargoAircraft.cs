using System;
using System.Collections.Generic;
using System.Text;

namespace AircraftSimulator.Domain.Models;

public sealed class HighAltitudeCargoAircraft : Aircraft
{
    private const string DefaultCategory = "High-Altitude Cargo";
    private const double DefaultRangeKm = 4800.0;
    private const double DefaultSpeedKmh = 780.0;
    private const double DefaultCeilingMeters = 13800.0;
    private const double DefaultRunwayMeters = 2200.0;

    public HighAltitudeCargoAircraft(string modelName)
        : base(modelName, DefaultCategory, DefaultRangeKm, DefaultSpeedKmh, DefaultCeilingMeters, DefaultRunwayMeters)
    {
    }
}