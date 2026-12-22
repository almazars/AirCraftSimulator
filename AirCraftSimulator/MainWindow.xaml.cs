using AircraftSimulator.Domain.Exceptions;
using AircraftSimulator.Domain.Models;
using AircraftSimulator.Domain.Services;
using AirCraftSimulator.Rendering;
using Microsoft.Win32;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AirCraftSimulator;

public partial class MainWindow : Window
{
    private const string JsonFileFilter = "Soubory scénáře JSON (*.json)|*.json|Všechny soubory (*.*)|*.*";
    private const string ImageFileFilter = "Obrázky mapy (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|Všechny soubory (*.*)|*.*";
    private const double EffectiveRangeRatio = 0.90;

    private static readonly Brush SuccessStatusBrush = new SolidColorBrush(Color.FromRgb(22, 163, 74));
    private static readonly Brush BlockedStatusBrush = new SolidColorBrush(Color.FromRgb(220, 38, 38));

    private static readonly IReadOnlyDictionary<string, string[]> SuggestedModelsByClass =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Regionální turbovrtulové"] = new[]
            {
                "ATR 72-600",
                "De Havilland Dash 8 Q400",
                "Embraer E175",
                "Saab 340B"
            },
            ["Střednětraťové dopravní"] = new[]
            {
                "Airbus A320neo",
                "Boeing 737 MAX 8",
                "Airbus A220-300",
                "Embraer E195-E2"
            },
            ["Dálkové velkokapacitní"] = new[]
            {
                "Boeing 777-300ER",
                "Airbus A350-900",
                "Boeing 787-9 Dreamliner",
                "Airbus A380-800"
            },
            ["Vysokohorské nákladní"] = new[]
            {
                "Boeing 747-8F",
                "Antonov An-124 Ruslan",
                "Boeing 777F",
                "Iljušin Il-76TD-90"
            }
        };

    private readonly RoutePlanner _routePlanner;
    private readonly ScenarioTemplateFactory _templateFactory;
    private readonly ScenarioJsonStorage _jsonStorage;
    private readonly MapCanvasRenderer _mapRenderer;
    private readonly FlightAnimationController _animationController;

    private SimulationScenario _currentScenario;
    private ImageSource? _customMapImage;

    public MainWindow()
    {
        InitializeComponent();

        _routePlanner = new RoutePlanner();
        _templateFactory = new ScenarioTemplateFactory(_routePlanner);
        _jsonStorage = new ScenarioJsonStorage(_routePlanner);
        _mapRenderer = new MapCanvasRenderer();
        _animationController = new FlightAnimationController();

        TemplateComboBox.ItemsSource = _templateFactory.CreateAllTemplates()
            .Select(template => new TemplateItem(template.Name, TranslateScenarioName(template.Name)))
            .ToList();
        TemplateComboBox.SelectedIndex = 0;

        UpdateAircraftClassPresets();

        _currentScenario = _templateFactory.CreateGermanyScenario();
        _animationController.AttachAndStart(AircraftOverlayCanvas);
        RefreshUserInterface();
    }

    private void MapCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RedrawMap();
    }

    private void LoadTemplateButton_Click(object sender, RoutedEventArgs e)
    {
        if (TemplateComboBox.SelectedItem is not TemplateItem selectedItem)
        {
            return;
        }

        SimulationScenario? match = _templateFactory.CreateAllTemplates()
            .FirstOrDefault(t => t.Name == selectedItem.InternalName);

        if (match is not null)
        {
            _customMapImage = null;
            _currentScenario = match;
            RefreshUserInterface();
        }
    }

    private void LoadCustomMapImageButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = ImageFileFilter };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            _customMapImage = new BitmapImage(new Uri(dialog.FileName, UriKind.Absolute));
            RedrawMap();
        }
        catch (Exception ex)
        {
            ShowError($"Nepodařilo se načíst obrázek mapy: {ex.Message}");
        }
    }

    private void SaveJsonButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = JsonFileFilter,
            FileName = $"{_currentScenario.Name.ToLowerInvariant()}_scenar.json"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            _jsonStorage.SaveToFile(dialog.FileName, _currentScenario);
            MessageBox.Show("Scénář byl úspěšně uložen.", "Uložení dokončeno", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (ScenarioStorageException ex)
        {
            ShowError($"Chyba při ukládání souboru: {ex.Message}");
        }
    }

    private void LoadJsonButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = JsonFileFilter };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            _customMapImage = null;
            _currentScenario = _jsonStorage.LoadFromFile(dialog.FileName);
            RefreshUserInterface();
        }
        catch (ScenarioStorageException ex)
        {
            ShowError($"Chyba při načítání souboru: {ex.Message}");
        }
    }

    private void PauseAnimationButton_Click(object sender, RoutedEventArgs e)
    {
        _animationController.TogglePause();
        PauseAnimationButton.Content = _animationController.IsRunning ? "Pozastavit let" : "Spustit let";
    }

    private void AnimationSpeedComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_animationController is null || AnimationSpeedComboBox.SelectedItem is not ComboBoxItem item)
        {
            return;
        }

        double multiplier = item.Content?.ToString() switch
        {
            "2×" => 2.0,
            "4×" => 4.0,
            _ => 1.0
        };

        _animationController.SetSpeedMultiplier(multiplier);
    }

    private void AddAirportModeToggle_StateChanged(object sender, RoutedEventArgs e)
    {
        bool isActive = AddAirportModeToggle.IsChecked == true;
        MapCanvas.Cursor = isActive ? Cursors.Cross : Cursors.Arrow;
        AddAirportModeToggle.Content = isActive
            ? "Režim aktivní — klikněte do mapy (Zrušit)"
            : "Aktivovat kliknutí do mapy pro přidání";
    }

    private void AircraftClassComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AircraftModelComboBox is null || AircraftSpecsTextBlock is null)
        {
            return;
        }

        UpdateAircraftClassPresets();
    }

    private void ToggleAircraftSpecsButton_StateChanged(object sender, RoutedEventArgs e)
    {
        if (AircraftSpecsPanel is null || ToggleAircraftSpecsButton is null)
        {
            return;
        }

        bool isExpanded = ToggleAircraftSpecsButton.IsChecked == true;
        AircraftSpecsPanel.Visibility = isExpanded ? Visibility.Visible : Visibility.Collapsed;
        ToggleAircraftSpecsButton.Content = isExpanded
            ? "Skrýt parametry třídy ▲"
            : "Zobrazit parametry třídy ▼";
    }

    private void UpdateAircraftClassPresets()
    {
        string selectedClass = GetSelectedAircraftClassName();
        if (string.IsNullOrEmpty(selectedClass))
        {
            return;
        }

        if (SuggestedModelsByClass.TryGetValue(selectedClass, out string[]? models))
        {
            AircraftModelComboBox.ItemsSource = models;
            AircraftModelComboBox.SelectedIndex = 0;
        }

        Aircraft sample = CreateAircraftForClass(selectedClass, "Sample");
        double effectiveRangeKm = sample.MaxRangeKm * EffectiveRangeRatio;

        AircraftSpecsTextBlock.Text =
            $"• Max. dolet: {sample.MaxRangeKm:F0} km (efektivně {effectiveRangeKm:F0} km s 10% rezervou)\n" +
            $"• Dostup (max. výška): {sample.MaxAltitudeMeters:F0} m\n" +
            $"• Cestovní rychlost: {sample.CruiseSpeedKmh:F0} km/h\n" +
            $"• Min. délka dráhy VPD: {sample.RequiredRunwayMeters:F0} m";
    }

    private void MapCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (AddAirportModeToggle.IsChecked != true)
        {
            return;
        }

        Point clickPosition = e.GetPosition(MapCanvas);
        if (!_mapRenderer.TryGetCellAtPosition(
            clickPosition,
            _currentScenario.Map,
            MapCanvas.ActualWidth,
            MapCanvas.ActualHeight,
            out GridPoint clickedCell))
        {
            return;
        }

        TryAddAirportAtCell(clickedCell);
    }

    private void TryAddAirportAtCell(GridPoint cell)
    {
        if (_currentScenario.Map.Airports.Any(airport => airport.Location == cell))
        {
            ShowError("Na této buňce mapy již letiště existuje.");
            return;
        }

        try
        {
            string airportName = AirportNameTextBox.Text.Trim();
            if (_currentScenario.Map.Airports.Any(airport =>
                airport.Name.Equals(airportName, StringComparison.OrdinalIgnoreCase)))
            {
                ShowError($"Letiště s názvem '{airportName}' již na mapě existuje.");
                return;
            }

            double runwayMeters = ParseDouble(RunwayLengthTextBox.Text, "Délka dráhy VPD");
            double elevationMeters = _currentScenario.Map.GetElevationAt(cell);
            bool hasRefueling = HasRefuelingCheckBox.IsChecked == true;

            var newAirport = new Airport(airportName, cell, runwayMeters, elevationMeters, hasRefueling);
            List<Airport> updatedAirports = _currentScenario.Map.Airports.Append(newAirport).ToList();

            _currentScenario = RebuildScenarioWithAirports(_currentScenario, updatedAirports);
            AirportNameTextBox.Text = $"Letiště {_currentScenario.Map.Airports.Count + 1}";
            AddAirportModeToggle.IsChecked = false;
            RefreshUserInterface();
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            ShowError(ex.Message);
        }
    }

    private void AddFlightButton_Click(object sender, RoutedEventArgs e)
    {
        if (OriginAirportComboBox.SelectedItem is not Airport origin ||
            DestinationAirportComboBox.SelectedItem is not Airport destination)
        {
            ShowError("Vyberte prosím letiště odletu i cílové letiště.");
            return;
        }

        try
        {
            Aircraft aircraft = CreateSelectedAircraft();
            string flightCode = FlightCodeTextBox.Text.Trim();

            RouteBuildResult route = _routePlanner.BuildRoute(_currentScenario.Map, aircraft, origin, destination);
            var flight = new ScheduledFlight(flightCode, aircraft, origin, destination, route);

            _currentScenario.AddFlight(flight);
            RefreshUserInterface();
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            ShowError(ex.Message);
        }
    }

    private void RemoveSelectedFlightButton_Click(object sender, RoutedEventArgs e)
    {
        if (FlightsListBox.SelectedItem is not FlightListItem selectedItem)
        {
            return;
        }

        _currentScenario.RemoveFlight(selectedItem.FlightCode);
        RefreshUserInterface();
    }

    private void FlightsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ScheduledFlight? selectedFlight = (FlightsListBox.SelectedItem as FlightListItem)?.Flight;
        UpdateRouteDetailsPanel(selectedFlight);
        RedrawMap();
    }

    private string GetSelectedAircraftClassName()
    {
        return (AircraftClassComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? string.Empty;
    }

    private Aircraft CreateSelectedAircraft()
    {
        string modelName = AircraftModelComboBox.Text.Trim();
        string selectedClass = GetSelectedAircraftClassName();
        return CreateAircraftForClass(selectedClass, modelName);
    }

    private static Aircraft CreateAircraftForClass(string selectedClass, string modelName)
    {
        return selectedClass switch
        {
            "Regionální turbovrtulové" => new RegionalAircraft(modelName),
            "Střednětraťové dopravní" => new MediumHaulAircraft(modelName),
            "Dálkové velkokapacitní" => new LongHaulAircraft(modelName),
            "Vysokohorské nákladní" => new HighAltitudeCargoAircraft(modelName),
            _ => throw new ArgumentException("Byla vybrána neznámá třída letadla.")
        };
    }

    private SimulationScenario RebuildScenarioWithAirports(
        SimulationScenario source,
        IReadOnlyList<Airport> updatedAirports)
    {
        TerrainMap oldMap = source.Map;
        double[,] elevations = ExtractElevationGrid(oldMap);
        var updatedMap = new TerrainMap(oldMap.RegionName, oldMap.CellSizeKm, elevations, updatedAirports);
        var updatedScenario = new SimulationScenario(source.Name, source.Description, updatedMap);

        foreach (ScheduledFlight oldFlight in source.Flights)
        {
            RouteBuildResult recalculatedRoute = _routePlanner.BuildRoute(
                updatedMap,
                oldFlight.Aircraft,
                oldFlight.Origin,
                oldFlight.Destination);

            updatedScenario.AddFlight(new ScheduledFlight(
                oldFlight.FlightCode,
                oldFlight.Aircraft,
                oldFlight.Origin,
                oldFlight.Destination,
                recalculatedRoute));
        }

        return updatedScenario;
    }

    private void RefreshUserInterface()
    {
        string localizedTitle = TranslateScenarioName(_currentScenario.Name);
        string localizedDescription = TranslateScenarioDescription(_currentScenario.Name, _currentScenario.Description);
        ScenarioDescriptionText.Text = $"{localizedTitle}: {localizedDescription}";

        OriginAirportComboBox.ItemsSource = _currentScenario.Map.Airports;
        DestinationAirportComboBox.ItemsSource = _currentScenario.Map.Airports;

        if (_currentScenario.Map.Airports.Count >= 2)
        {
            OriginAirportComboBox.SelectedIndex = 0;
            DestinationAirportComboBox.SelectedIndex = _currentScenario.Map.Airports.Count - 1;
        }

        List<FlightListItem> items = _currentScenario.Flights
            .Select(CreateFlightListItem)
            .ToList();

        FlightsListBox.ItemsSource = items;
        if (items.Count > 0)
        {
            FlightsListBox.SelectedIndex = items.Count - 1;
        }
        else
        {
            UpdateRouteDetailsPanel(null);
        }

        RedrawMap();
    }

    private void RedrawMap()
    {
        ScheduledFlight? selectedFlight = (FlightsListBox.SelectedItem as FlightListItem)?.Flight;
        _mapRenderer.Render(MapCanvas, _currentScenario, selectedFlight, _customMapImage);
        _animationController.UpdateScenario(_currentScenario, selectedFlight);
    }

    private static string TranslateScenarioName(string internalName)
    {
        return internalName switch
        {
            "Germany" => "Německo",
            "Himalayas" => "Himálaj",
            "USA" => "USA",
            _ => internalName
        };
    }

    private static string TranslateScenarioDescription(string internalName, string fallbackDescription)
    {
        return internalName switch
        {
            "Germany" => "Hustá síť regionálních a střednětraťových linek s alpským pohraničím na jihu.",
            "Himalayas" => "Extrémní horský terén: vysokohorská letadla přelétají štíty, regionální obletí údolím.",
            "USA" => "Transkontinentální vzdálenosti: přímé dálkové lety vs. regionální lety s dotankováním.",
            _ => fallbackDescription
        };
    }

    private static string TranslateAircraftCategory(string categoryName)
    {
        return categoryName switch
        {
            "Regional Turboprop" => "Regionální turbovrtulové",
            "Medium-Haul Jet" => "Střednětraťové dopravní",
            "Long-Haul Widebody" => "Dálkové velkokapacitní",
            "High-Altitude Cargo" => "Vysokohorské nákladní",
            _ => categoryName
        };
    }

    private void UpdateRouteDetailsPanel(ScheduledFlight? flight)
    {
        if (flight is null)
        {
            RouteDetailsText.Text = "Není vybrán žádný let. Zvolte let ze seznamu nebo vytvořte novou trasu.";
            return;
        }

        if (!flight.RouteResult.IsSuccess)
        {
            RouteDetailsText.Text =
                $"Let: {flight.FlightCode} ({flight.Aircraft.ModelName})\n" +
                $"Stav: TRASA NELZE NAPLÁNOVAT\n\n" +
                $"Důvod: {flight.RouteResult.FailureReason}";
            return;
        }

        string stopsText = flight.RouteResult.StopoverAirports.Count == 0
            ? "Přímý let (bez mezipřistání)"
            : string.Join(" → ", flight.RouteResult.StopoverAirports.Select(a => a.Name));

        RouteDetailsText.Text =
            $"Let: {flight.FlightCode} ({TranslateAircraftCategory(flight.Aircraft.CategoryName)})\n" +
            $"Model letadla: {flight.Aircraft.ModelName}\n" +
            $"Trasa: {flight.Origin.Name} → {flight.Destination.Name}\n" +
            $"Celková vzdálenost: {flight.RouteResult.TotalDistanceKm:F0} km\n" +
            $"Odhadovaná doba letu: {flight.GetEstimatedDurationHours():F1} hod.\n" +
            $"Mezipřistání (palivo): {stopsText}";
    }

    private static FlightListItem CreateFlightListItem(ScheduledFlight flight)
    {
        string summary = $"{flight.Origin.Name} → {flight.Destination.Name} ({flight.Aircraft.ModelName})";
        string status = flight.RouteResult.IsSuccess
            ? $"OK ({flight.RouteResult.TotalDistanceKm:F0} km)"
            : "BLOKOVÁNO";
        Brush statusBrush = flight.RouteResult.IsSuccess ? SuccessStatusBrush : BlockedStatusBrush;

        return new FlightListItem(flight.FlightCode, summary, status, statusBrush, flight);
    }

    private static double[,] ExtractElevationGrid(TerrainMap map)
    {
        double[,] grid = new double[map.Columns, map.Rows];
        for (int col = 0; col < map.Columns; col++)
        {
            for (int row = 0; row < map.Rows; row++)
            {
                grid[col, row] = map.GetElevationAt(new GridPoint(col, row));
            }
        }

        return grid;
    }

    private static double ParseDouble(string rawValue, string fieldName)
    {
        if (!double.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double result))
        {
            throw new FormatException($"Pole '{fieldName}' musí obsahovat platné číslo.");
        }

        return result;
    }

    private static void ShowError(string message)
    {
        MessageBox.Show(message, "Chyba validace / simulace", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private sealed record TemplateItem(string InternalName, string DisplayName);

    private sealed record FlightListItem(
        string FlightCode,
        string Summary,
        string StatusText,
        Brush StatusBrush,
        ScheduledFlight Flight);
}