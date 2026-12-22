using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using AircraftSimulator.Domain.Models;

namespace AirCraftSimulator.Rendering;

public sealed class FlightAnimationController
{
    private const double FrameIntervalMs = 30.0;
    private const double BaseProgressStepPerTick = 0.0045;
    private const double ReferenceCruiseSpeedKmh = 800.0;
    private const double SelectedPlaneScale = 1.25;
    private const double RegularPlaneScale = 0.95;

    private const string AirplanePathGeometry =
        "M 13,0 L 3,-2 L -3,-11 L -6,-11 L -4,-2 L -10,-2 L -12,-5 L -14,-5 L -12,0 L -14,5 L -12,5 L -10,2 L -4,2 L -6,11 L -3,11 L 3,2 Z";

    private static readonly Brush SelectedPlaneFill = new SolidColorBrush(Color.FromRgb(220, 38, 38));
    private static readonly Brush RegularPlaneFill = new SolidColorBrush(Color.FromRgb(30, 41, 59));
    private static readonly Brush PlaneBadgeBackground = new SolidColorBrush(Color.FromArgb(215, 255, 255, 255));

    private readonly DispatcherTimer _timer;
    private readonly Dictionary<string, double> _flightProgress = new(StringComparer.OrdinalIgnoreCase);

    private Canvas? _overlayCanvas;
    private SimulationScenario? _scenario;
    private ScheduledFlight? _selectedFlight;
    private double _speedMultiplier = 1.0;

    public FlightAnimationController()
    {
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(FrameIntervalMs)
        };
        _timer.Tick += OnTimerTick;
    }

    public bool IsRunning => _timer.IsEnabled;

    public void AttachAndStart(Canvas overlayCanvas)
    {
        ArgumentNullException.ThrowIfNull(overlayCanvas);
        _overlayCanvas = overlayCanvas;
        _timer.Start();
    }

    public void UpdateScenario(SimulationScenario scenario, ScheduledFlight? selectedFlight)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        _scenario = scenario;
        _selectedFlight = selectedFlight;
        SynchronizeProgressEntries(scenario.Flights);
        RenderFrame();
    }

    public void TogglePause()
    {
        if (_timer.IsEnabled)
        {
            _timer.Stop();
        }
        else
        {
            _timer.Start();
        }
    }

    public void SetSpeedMultiplier(double multiplier)
    {
        if (multiplier <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Násobitel rychlosti musí být kladný.");
        }

        _speedMultiplier = multiplier;
    }

    public void RenderFrame()
    {
        if (_overlayCanvas is null || _scenario is null)
        {
            return;
        }

        _overlayCanvas.Children.Clear();
        if (_overlayCanvas.ActualWidth <= 0 || _overlayCanvas.ActualHeight <= 0)
        {
            return;
        }

        double cellWidth = _overlayCanvas.ActualWidth / _scenario.Map.Columns;
        double cellHeight = _overlayCanvas.ActualHeight / _scenario.Map.Rows;

        foreach (ScheduledFlight flight in _scenario.Flights)
        {
            if (!flight.RouteResult.IsSuccess || flight.RouteResult.Waypoints.Count < 2)
            {
                continue;
            }

            double progress = _flightProgress.GetValueOrDefault(flight.FlightCode, 0.0);
            bool isSelected = flight == _selectedFlight;
            DrawAircraftOnRoute(_overlayCanvas, flight, progress, isSelected, cellWidth, cellHeight);
        }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_scenario is null)
        {
            return;
        }

        foreach (ScheduledFlight flight in _scenario.Flights)
        {
            if (!flight.RouteResult.IsSuccess)
            {
                continue;
            }

            double speedRatio = flight.Aircraft.CruiseSpeedKmh / ReferenceCruiseSpeedKmh;
            double current = _flightProgress.GetValueOrDefault(flight.FlightCode, 0.0);
            double next = current + (BaseProgressStepPerTick * speedRatio * _speedMultiplier);
            _flightProgress[flight.FlightCode] = next >= 1.0 ? next - 1.0 : next;
        }

        RenderFrame();
    }

    private void SynchronizeProgressEntries(IReadOnlyList<ScheduledFlight> flights)
    {
        var activeCodes = new HashSet<string>(flights.Select(f => f.FlightCode), StringComparer.OrdinalIgnoreCase);
        List<string> staleCodes = _flightProgress.Keys.Where(code => !activeCodes.Contains(code)).ToList();

        foreach (string staleCode in staleCodes)
        {
            _flightProgress.Remove(staleCode);
        }

        for (int i = 0; i < flights.Count; i++)
        {
            string code = flights[i].FlightCode;
            if (!_flightProgress.ContainsKey(code))
            {
                _flightProgress[code] = (i * 0.27) % 1.0;
            }
        }
    }

    private static void DrawAircraftOnRoute(
        Canvas canvas,
        ScheduledFlight flight,
        double progress,
        bool isSelected,
        double cellWidth,
        double cellHeight)
    {
        List<Point> points = flight.RouteResult.Waypoints
            .Select(wp => new Point((wp.Column + 0.5) * cellWidth, (wp.Row + 0.5) * cellHeight))
            .ToList();

        (Point position, double headingDegrees) = InterpolatePose(points, progress);

        var transformGroup = new TransformGroup();
        double scale = isSelected ? SelectedPlaneScale : RegularPlaneScale;
        transformGroup.Children.Add(new ScaleTransform(scale, scale));
        transformGroup.Children.Add(new RotateTransform(headingDegrees));

        var planeShape = new Path
        {
            Data = Geometry.Parse(AirplanePathGeometry),
            Fill = isSelected ? SelectedPlaneFill : RegularPlaneFill,
            Stroke = Brushes.White,
            StrokeThickness = 1.4,
            RenderTransform = transformGroup
        };

        Canvas.SetLeft(planeShape, position.X);
        Canvas.SetTop(planeShape, position.Y);
        canvas.Children.Add(planeShape);

        AddCallsignTag(canvas, flight.FlightCode, position, isSelected);
    }

    private static void AddCallsignTag(Canvas canvas, string flightCode, Point position, bool isSelected)
    {
        var label = new TextBlock
        {
            Text = flightCode,
            FontSize = isSelected ? 11.5 : 10.0,
            FontWeight = FontWeights.Bold,
            Foreground = isSelected ? SelectedPlaneFill : RegularPlaneFill
        };

        var badge = new Border
        {
            Background = PlaneBadgeBackground,
            BorderBrush = isSelected ? SelectedPlaneFill : Brushes.SlateGray,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(4, 0, 4, 0),
            Child = label
        };

        Canvas.SetLeft(badge, position.X + 10);
        Canvas.SetTop(badge, position.Y + 8);
        canvas.Children.Add(badge);
    }

    private static (Point Position, double HeadingDegrees) InterpolatePose(List<Point> points, double progress)
    {
        double totalLength = 0.0;
        var segmentLengths = new double[points.Count - 1];

        for (int i = 0; i < points.Count - 1; i++)
        {
            double dx = points[i + 1].X - points[i].X;
            double dy = points[i + 1].Y - points[i].Y;
            segmentLengths[i] = Math.Sqrt((dx * dx) + (dy * dy));
            totalLength += segmentLengths[i];
        }

        if (totalLength <= 0.0)
        {
            return (points[0], 0.0);
        }

        double targetDistance = Math.Clamp(progress, 0.0, 1.0) * totalLength;
        double accumulated = 0.0;

        for (int i = 0; i < segmentLengths.Length; i++)
        {
            double segLen = segmentLengths[i];
            if (accumulated + segLen >= targetDistance || i == segmentLengths.Length - 1)
            {
                double localRatio = segLen > 0.0 ? (targetDistance - accumulated) / segLen : 0.0;
                double x = points[i].X + ((points[i + 1].X - points[i].X) * localRatio);
                double y = points[i].Y + ((points[i + 1].Y - points[i].Y) * localRatio);
                double angle = Math.Atan2(points[i + 1].Y - points[i].Y, points[i + 1].X - points[i].X) * (180.0 / Math.PI);
                return (new Point(x, y), angle);
            }

            accumulated += segLen;
        }

        return (points[^1], 0.0);
    }
}