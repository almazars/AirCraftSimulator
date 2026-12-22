using System;
using System.Collections.Generic;
using System.Text;

namespace AircraftSimulator.Domain.Models;

public sealed class LongHaulAircraft : Aircraft
{
    private const string DefaultCategory = "Long-Haul Widebody";
    private const double DefaultRangeKm = 13500.0;
    private const double DefaultSpeedKmh = 910.0;
    private const double DefaultCeilingMeters = 12500.0;
    private const double DefaultRunwayMeters = 3100.0;

    public LongHaulAircraft(string modelName)
        : base(modelName, DefaultCategory, DefaultRangeKm, DefaultSpeedKmh, DefaultCeilingMeters, DefaultRunwayMeters)
    {
    }
}
