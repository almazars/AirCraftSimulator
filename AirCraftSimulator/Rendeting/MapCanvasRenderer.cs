using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using AircraftSimulator.Domain.Models;

namespace AirCraftSimulator.Rendering;


public sealed class MapCanvasRenderer
{
    private const double SeaLevelMaxMeters = 50.0;
    private const double LowlandMaxMeters = 900.0;
    private const double HighlandMaxMeters = 3000.0;
    private const double ExtremeMountainMinMeters = 5000.0;

    private const double AirportMarkerRadius = 8.0;
    private const double StopoverMarkerRadius = 6.5;
    private const double SelectedRouteCasingThickness = 7.0;
    private const double SelectedRouteThickness = 4.0;
    private const double InactiveRouteThickness = 2.0;

    private const double LabelOffsetX = 11.0;
    private const double LabelOffsetY = -12.0;
    private const double LabelRightEdgeMargin = 135.0;
    private const double LabelBottomEdgeMargin = 32.0;
    private const double LabelFontSize = 13.0;

    private static readonly Brush SeaOverlayBrush = new SolidColorBrush(Color.FromArgb(95, 59, 130, 246));
    private static readonly Brush LowlandOverlayBrush = new SolidColorBrush(Color.FromArgb(45, 34, 197, 94));
    private static readonly Brush HighlandOverlayBrush = new SolidColorBrush(Color.FromArgb(145, 180, 135, 75));
    private static readonly Brush MountainOverlayBrush = new SolidColorBrush(Color.FromArgb(185, 100, 92, 85));
    private static readonly Brush PeakOverlayBrush = new SolidColorBrush(Color.FromArgb(225, 248, 250, 252));
    private static readonly Brush GridLineBrush = new SolidColorBrush(Color.FromArgb(35, 15, 23, 42));

    private static readonly Brush SelectedRouteCasingBrush = Brushes.White;
    private static readonly Brush SelectedRouteBrush = new SolidColorBrush(Color.FromRgb(220, 38, 38));
    private static readonly Brush InactiveRouteBrush = new SolidColorBrush(Color.FromArgb(155, 30, 41, 59));

    private static readonly Brush AirportFillBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11));
    private static readonly Brush AirportStrokeBrush = new SolidColorBrush(Color.FromRgb(15, 23, 42));
    private static readonly Brush StopoverFillBrush = new SolidColorBrush(Color.FromRgb(2, 132, 199));
    private static readonly Brush LabelBackgroundBrush = new SolidColorBrush(Color.FromRgb(15, 23, 42));
    private static readonly Brush LabelBorderBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11));

    private readonly GeographicOverlayProvider _geographicProvider = new();

    public void Render(
        Canvas canvas,
        SimulationScenario scenario,
        ScheduledFlight? selectedFlight,
        ImageSource? customMapImage = null)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(scenario);

        canvas.Children.Clear();

        if (canvas.ActualWidth <= 0 || canvas.ActualHeight <= 0)
        {
            return;
        }

        DrawMapBackdrop(canvas, scenario.Map.RegionName, customMapImage);

        TerrainMap map = scenario.Map;
        double cellWidth = canvas.ActualWidth / map.Columns;
        double cellHeight = canvas.ActualHeight / map.Rows;

        DrawTerrainGrid(canvas, map, cellWidth, cellHeight);
        DrawAllRoutes(canvas, scenario.Flights, selectedFlight, cellWidth, cellHeight);
        DrawAirports(canvas, map.Airports, cellWidth, cellHeight);
    }

    public bool TryGetCellAtPosition(
        Point clickPosition,
        TerrainMap map,
        double canvasWidth,
        double canvasHeight,
        out GridPoint point)
    {
        ArgumentNullException.ThrowIfNull(map);

        if (canvasWidth <= 0 || canvasHeight <= 0)
        {
            point = default;
            return false;
        }

        int column = (int)(clickPosition.X / (canvasWidth / map.Columns));
        int row = (int)(clickPosition.Y / (canvasHeight / map.Rows));
        point = new GridPoint(column, row);

        return map.IsWithinBounds(point);
    }

    private void DrawMapBackdrop(Canvas canvas, string regionName, ImageSource? customMapImage)
    {
        if (customMapImage is not null)
        {
            var image = new Image
            {
                Source = customMapImage,
                Width = canvas.ActualWidth,
                Height = canvas.ActualHeight,
                Stretch = Stretch.Fill
            };
            canvas.Children.Add(image);
            return;
        }

        _geographicProvider.DrawGeographicBase(canvas, regionName, canvas.ActualWidth, canvas.ActualHeight);
    }

    private static void DrawTerrainGrid(Canvas canvas, TerrainMap map, double cellWidth, double cellHeight)
    {
        for (int col = 0; col < map.Columns; col++)
        {
            for (int row = 0; row < map.Rows; row++)
            {
                double elevation = map.GetElevationAt(new GridPoint(col, row));
                var cellRect = new Rectangle
                {
                    Width = cellWidth + 0.5,
                    Height = cellHeight + 0.5,
                    Fill = GetElevationBrush(elevation),
                    Stroke = GridLineBrush,
                    StrokeThickness = 0.5,
                    ToolTip = $"Buňka [{col}, {row}] — Nadmořská výška: {elevation:F0} m"
                };

                Canvas.SetLeft(cellRect, col * cellWidth);
                Canvas.SetTop(cellRect, row * cellHeight);
                canvas.Children.Add(cellRect);
            }
        }
    }

    private static void DrawAllRoutes(
        Canvas canvas,
        IReadOnlyList<ScheduledFlight> flights,
        ScheduledFlight? selectedFlight,
        double cellWidth,
        double cellHeight)
    {
        foreach (ScheduledFlight flight in flights)
        {
            if (!flight.RouteResult.IsSuccess || flight == selectedFlight)
            {
                continue;
            }

            DrawInactiveRoute(canvas, flight.RouteResult, cellWidth, cellHeight);
        }

        if (selectedFlight is not null && selectedFlight.RouteResult.IsSuccess)
        {
            DrawSelectedRoute(canvas, selectedFlight.RouteResult, cellWidth, cellHeight);
        }
    }

    private static void DrawInactiveRoute(
        Canvas canvas,
        RouteBuildResult route,
        double cellWidth,
        double cellHeight)
    {
        Polyline line = CreateRoutePolyline(route.Waypoints, cellWidth, cellHeight);
        line.Stroke = InactiveRouteBrush;
        line.StrokeThickness = InactiveRouteThickness;
        line.StrokeDashArray = new DoubleCollection { 4, 2 };
        canvas.Children.Add(line);
    }

    private static void DrawSelectedRoute(
        Canvas canvas,
        RouteBuildResult route,
        double cellWidth,
        double cellHeight)
    {
        Polyline casing = CreateRoutePolyline(route.Waypoints, cellWidth, cellHeight);
        casing.Stroke = SelectedRouteCasingBrush;
        casing.StrokeThickness = SelectedRouteCasingThickness;
        canvas.Children.Add(casing);

        Polyline mainLine = CreateRoutePolyline(route.Waypoints, cellWidth, cellHeight);
        mainLine.Stroke = SelectedRouteBrush;
        mainLine.StrokeThickness = SelectedRouteThickness;
        canvas.Children.Add(mainLine);

        DrawStopoverMarkers(canvas, route.StopoverAirports, cellWidth, cellHeight);
    }

    private static Polyline CreateRoutePolyline(
        IReadOnlyList<GridPoint> waypoints,
        double cellWidth,
        double cellHeight)
    {
        var polyline = new Polyline
        {
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };

        foreach (GridPoint waypoint in waypoints)
        {
            polyline.Points.Add(GetCellCenter(waypoint, cellWidth, cellHeight));
        }

        return polyline;
    }

    private static void DrawStopoverMarkers(
        Canvas canvas,
        IReadOnlyList<Airport> stopovers,
        double cellWidth,
        double cellHeight)
    {
        foreach (Airport stopover in stopovers)
        {
            Point center = GetCellCenter(stopover.Location, cellWidth, cellHeight);
            var marker = new Ellipse
            {
                Width = StopoverMarkerRadius * 2,
                Height = StopoverMarkerRadius * 2,
                Fill = StopoverFillBrush,
                Stroke = Brushes.White,
                StrokeThickness = 2.0,
                ToolTip = $"Mezipřistání (doplnění paliva): {stopover.Name}"
            };

            Canvas.SetLeft(marker, center.X - StopoverMarkerRadius);
            Canvas.SetTop(marker, center.Y - StopoverMarkerRadius);
            canvas.Children.Add(marker);
        }
    }

    private static void DrawAirports(
        Canvas canvas,
        IReadOnlyList<Airport> airports,
        double cellWidth,
        double cellHeight)
    {
        foreach (Airport airport in airports)
        {
            Point center = GetCellCenter(airport.Location, cellWidth, cellHeight);
            AddAirportCircle(canvas, airport, center);
            AddAirportLabelBadge(canvas, airport, center);
        }
    }

    private static void AddAirportCircle(Canvas canvas, Airport airport, Point center)
    {
        var circle = new Ellipse
        {
            Width = AirportMarkerRadius * 2,
            Height = AirportMarkerRadius * 2,
            Fill = AirportFillBrush,
            Stroke = AirportStrokeBrush,
            StrokeThickness = 2.5,
            ToolTip = $"Letiště: {airport.Name} | Délka VPD: {airport.RunwayLengthMeters:F0} m | Výška: {airport.ElevationMeters:F0} m"
        };

        Canvas.SetLeft(circle, center.X - AirportMarkerRadius);
        Canvas.SetTop(circle, center.Y - AirportMarkerRadius);
        canvas.Children.Add(circle);
    }

    private static void AddAirportLabelBadge(Canvas canvas, Airport airport, Point center)
    {
        var textBlock = new TextBlock
        {
            Text = airport.Name,
            Foreground = Brushes.White,
            FontSize = LabelFontSize,
            FontWeight = FontWeights.Bold
        };

        var badge = new Border
        {
            Background = LabelBackgroundBrush,
            BorderBrush = LabelBorderBrush,
            BorderThickness = new Thickness(1.2),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 2, 6, 2),
            Child = textBlock,
            IsHitTestVisible = false
        };

        double left = center.X + LabelOffsetX;
        if (left + LabelRightEdgeMargin > canvas.ActualWidth)
        {
            left = Math.Max(4.0, center.X - LabelRightEdgeMargin);
        }

        double top = center.Y + LabelOffsetY;
        if (top + LabelBottomEdgeMargin > canvas.ActualHeight)
        {
            top = Math.Max(4.0, center.Y - LabelBottomEdgeMargin);
        }

        Canvas.SetLeft(badge, left);
        Canvas.SetTop(badge, top);
        canvas.Children.Add(badge);
    }

    private static Point GetCellCenter(GridPoint point, double cellWidth, double cellHeight)
    {
        return new Point(
            (point.Column + 0.5) * cellWidth,
            (point.Row + 0.5) * cellHeight);
    }

    private static Brush GetElevationBrush(double elevationMeters)
    {
        if (elevationMeters <= SeaLevelMaxMeters)
        {
            return SeaOverlayBrush;
        }

        if (elevationMeters <= LowlandMaxMeters)
        {
            return LowlandOverlayBrush;
        }

        if (elevationMeters <= HighlandMaxMeters)
        {
            return HighlandOverlayBrush;
        }

        if (elevationMeters < ExtremeMountainMinMeters)
        {
            return MountainOverlayBrush;
        }

        return PeakOverlayBrush;
    }
}