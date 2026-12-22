using System;
using System.Collections.Generic;

namespace AircraftSimulator.Domain.Models;

public sealed class SimulationScenario
{
    private readonly List<ScheduledFlight> _flights;

    public SimulationScenario(
        string name,
        string description,
        TerrainMap map,
        IEnumerable<ScheduledFlight>? initialFlights = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Název scénáře nesmí být prázdný.", nameof(name));
        }

        ArgumentNullException.ThrowIfNull(map);

        Name = name;
        Description = description ?? string.Empty;
        Map = map;
        _flights = initialFlights?.ToList() ?? new List<ScheduledFlight>();
    }

    public string Name { get; }
    public string Description { get; }
    public TerrainMap Map { get; }
    public IReadOnlyList<ScheduledFlight> Flights => _flights.AsReadOnly();

    public void AddFlight(ScheduledFlight flight)
    {
        ArgumentNullException.ThrowIfNull(flight);
        _flights.Add(flight);
    }

    public bool RemoveFlight(string flightCode)
    {
        if (string.IsNullOrWhiteSpace(flightCode))
        {
            return false;
        }

        ScheduledFlight? existing = _flights.FirstOrDefault(
            flight => flight.FlightCode.Equals(flightCode, StringComparison.OrdinalIgnoreCase));

        return existing is not null && _flights.Remove(existing);
    }
}