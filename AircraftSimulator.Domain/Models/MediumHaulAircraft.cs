using System;
using System.Collections.Generic;
using System.Text;

namespace AircraftSimulator.Domain.Models;

public sealed class MediumHaulAircraft : Aircraft
{
    private const string DefaultCategory = "Medium-Haul Jet";
    private const double DefaultRangeKm = 5500.0;
    private const double DefaultSpeedKmh = 840.0;
    private const double DefaultCeilingMeters = 11500.0;
    private const double DefaultRunwayMeters = 2100.0;

    public MediumHaulAircraft(string modelName)
        : base(modelName, DefaultCategory, DefaultRangeKm, DefaultSpeedKmh, DefaultCeilingMeters, DefaultRunwayMeters)
    {
    }
}
     