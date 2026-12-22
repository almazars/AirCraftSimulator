using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AirCraftSimulator.Rendering;

public sealed class GeographicOverlayProvider
{
    private static readonly Brush OceanBrush = new SolidColorBrush(Color.FromRgb(147, 197, 253));
    private static readonly Brush NeighborLandBrush = new SolidColorBrush(Color.FromRgb(226, 232, 240));
    private static readonly Brush CountryLandBrush = new SolidColorBrush(Color.FromRgb(220, 237, 218));
    private static readonly Brush CountryBorderBrush = new SolidColorBrush(Color.FromRgb(71, 85, 105));
    private static readonly Brush RiverBrush = new SolidColorBrush(Color.FromRgb(59, 130, 246));

    private static readonly Point[] GermanyOutline =
    {
        new(0.41, 0.04), new(0.50, 0.05), new(0.54, 0.13), new(0.66, 0.12),
        new(0.77, 0.15), new(0.82, 0.28), new(0.84, 0.42), new(0.73, 0.50),
        new(0.62, 0.58), new(0.75, 0.72), new(0.72, 0.87), new(0.56, 0.90),
        new(0.38, 0.89), new(0.32, 0.78), new(0.20, 0.68), new(0.18, 0.48),
        new(0.24, 0.30), new(0.36, 0.20)
    };

    private static readonly Point[] RhineRiverPoints =
    {
        new(0.35, 0.88), new(0.34, 0.72), new(0.36, 0.63), new(0.24, 0.52), new(0.19, 0.41)
    };

    private static readonly Point[] UsaOutline =
    {
        new(0.07, 0.16), new(0.24, 0.18), new(0.48, 0.18), new(0.64, 0.22),
        new(0.76, 0.28), new(0.86, 0.22), new(0.94, 0.18), new(0.95, 0.32),
        new(0.88, 0.48), new(0.80, 0.68), new(0.83, 0.86), new(0.76, 0.86),
        new(0.72, 0.74), new(0.58, 0.75), new(0.49, 0.86), new(0.42, 0.74),
        new(0.28, 0.72), new(0.13, 0.72), new(0.08, 0.56), new(0.06, 0.34)
    };

    private static readonly Point[] GreatLakesOutline =
    {
        new(0.58, 0.23), new(0.68, 0.22), new(0.73, 0.29), new(0.65, 0.34), new(0.61, 0.28)
    };

    private static readonly Point[] GangesRiverPoints =
    {
        new(0.05, 0.62), new(0.18, 0.70), new(0.36, 0.82), new(0.56, 0.86), new(0.74, 0.94)
    };

    public void DrawGeographicBase(Canvas canvas, string regionName, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(canvas);

        switch (regionName)
        {
            case "Germany":
                DrawGermanyMap(canvas, width, height);
                break;
            case "USA":
                DrawUsaMap(canvas, width, height);
                break;
            case "Himalayas":
                DrawHimalayasMap(canvas, width, height);
                break;
            default:
                DrawDefaultBackdrop(canvas, width, height, CountryLandBrush);
                break;
        }
    }

    private static void DrawGermanyMap(Canvas canvas, double width, double height)
    {
        DrawDefaultBackdrop(canvas, width, height, NeighborLandBrush);

        var northBalticSea = new Rectangle
        {
            Width = width,
            Height = height * 0.16,
            Fill = OceanBrush
        };
        canvas.Children.Add(northBalticSea);

        canvas.Children.Add(CreateScaledPolygon(GermanyOutline, width, height, CountryLandBrush, CountryBorderBrush, 2.0));
        canvas.Children.Add(CreateScaledPolyline(RhineRiverPoints, width, height, RiverBrush, 2.5));
    }

    private static void DrawUsaMap(Canvas canvas, double width, double height)
    {
        DrawDefaultBackdrop(canvas, width, height, OceanBrush);
        canvas.Children.Add(CreateScaledPolygon(UsaOutline, width, height, CountryLandBrush, CountryBorderBrush, 2.0));
        canvas.Children.Add(CreateScaledPolygon(GreatLakesOutline, width, height, OceanBrush, CountryBorderBrush, 1.2));
    }

    private static void DrawHimalayasMap(Canvas canvas, double width, double height)
    {
        DrawDefaultBackdrop(canvas, width, height, CountryLandBrush);
        canvas.Children.Add(CreateScaledPolyline(GangesRiverPoints, width, height, RiverBrush, 2.5));
    }

    private static void DrawDefaultBackdrop(Canvas canvas, double width, double height, Brush fill)
    {
        var background = new Rectangle
        {
            Width = width,
            Height = height,
            Fill = fill
        };
        canvas.Children.Add(background);
    }

    private static Polygon CreateScaledPolygon(
        Point[] normalizedPoints,
        double width,
        double height,
        Brush fill,
        Brush stroke,
        double strokeThickness)
    {
        var polygon = new Polygon
        {
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = strokeThickness,
            StrokeLineJoin = PenLineJoin.Round
        };

        foreach (Point pt in normalizedPoints)
        {
            polygon.Points.Add(new Point(pt.X * width, pt.Y * height));
        }

        return polygon;
    }

    private static Polyline CreateScaledPolyline(
        Point[] normalizedPoints,
        double width,
        double height,
        Brush stroke,
        double strokeThickness)
    {
        var polyline = new Polyline
        {
            Stroke = stroke,
            StrokeThickness = strokeThickness,
            StrokeLineJoin = PenLineJoin.Round
        };

        foreach (Point pt in normalizedPoints)
        {
            polyline.Points.Add(new Point(pt.X * width, pt.Y * height));
        }

        return polyline;
    }
}