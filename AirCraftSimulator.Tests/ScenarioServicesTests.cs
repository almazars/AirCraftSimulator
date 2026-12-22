using System;
using System.Collections.Generic;
using System.Text;
using AircraftSimulator.Domain.Exceptions;
using AircraftSimulator.Domain.Models;
using AircraftSimulator.Domain.Services;
using Xunit;

namespace AircraftSimulator.Tests;

public sealed class ScenarioServicesTests
{
    [Fact]
    public void CreateAllTemplates_ReturnsGermanyHimalayasAndUsaWithValidFlights()
    {
        var factory = new ScenarioTemplateFactory();
        IReadOnlyList<SimulationScenario> templates = factory.CreateAllTemplates();

        Assert.Equal(3, templates.Count);
        Assert.Contains(templates, s => s.Name == "Germany");
        Assert.Contains(templates, s => s.Name == "Himalayas");
        Assert.Contains(templates, s => s.Name == "USA");

        foreach (SimulationScenario scenario in templates)
        {
            Assert.NotEmpty(scenario.Map.Airports);
            Assert.NotEmpty(scenario.Flights);
            Assert.All(scenario.Flights, flight => Assert.True(flight.RouteResult.IsSuccess));
        }
    }

    [Fact]
    public void SaveAndLoadFromFile_PreservesScenarioAndRecalculatesRoutes()
    {
        var factory = new ScenarioTemplateFactory();
        var storage = new ScenarioJsonStorage();
        SimulationScenario original = factory.CreateGermanyScenario();

        string tempFilePath = Path.Combine(Path.GetTempPath(), $"scenario_test_{Guid.NewGuid():N}.json");

        try
        {
            storage.SaveToFile(tempFilePath, original);
            SimulationScenario loaded = storage.LoadFromFile(tempFilePath);

            Assert.Equal(original.Name, loaded.Name);
            Assert.Equal(original.Map.Airports.Count, loaded.Map.Airports.Count);
            Assert.Equal(original.Flights.Count, loaded.Flights.Count);
            Assert.Equal(original.Flights[0].FlightCode, loaded.Flights[0].FlightCode);
            Assert.True(loaded.Flights[0].RouteResult.IsSuccess);
        }
        finally
        {
            if (File.Exists(tempFilePath))
            {
                File.Delete(tempFilePath);
            }
        }
    }

    [Fact]
    public void LoadFromFile_CorruptedJsonContent_ThrowsScenarioStorageException()
    {
        var storage = new ScenarioJsonStorage();
        string tempFilePath = Path.Combine(Path.GetTempPath(), $"corrupted_test_{Guid.NewGuid():N}.json");

        try
        {
            File.WriteAllText(tempFilePath, "{ invalid json content :::");

            Assert.Throws<ScenarioStorageException>(() => storage.LoadFromFile(tempFilePath));
        }
        finally
        {
            if (File.Exists(tempFilePath))
            {
                File.Delete(tempFilePath);
            }
        }
    }
}