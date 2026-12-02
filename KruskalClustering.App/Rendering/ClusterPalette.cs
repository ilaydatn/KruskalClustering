using SP = ScottPlot;

namespace KruskalClustering.App.Rendering;

/// <summary>
/// Colours by cluster index. The first 10 clusters use Category10 (Category20 pairs dark/light
/// shades, making adjacent clusters look alike). Beyond that, hues are rotated by the golden
/// angle (≈137.5°) so consecutive clusters remain distinct.
/// </summary>
public static class ClusterPalette
{
    private static readonly SP.IPalette BasePalette = new SP.Palettes.Category10();

    /// <summary>Single colour used in the original data view.</summary>
    public static SP.Color Neutral { get; } = SP.Color.FromHex("#4A6FA5");

    public static SP.Color Get(int cluster)
    {
        if (cluster < BasePalette.Colors.Length)
            return BasePalette.GetColor(cluster);

        double hue = (cluster * 137.508) % 360.0;
        return FromHsv(hue, 0.65, 0.85);
    }

    private static SP.Color FromHsv(double h, double s, double v)
    {
        double c = v * s;
        double x = c * (1 - Math.Abs(h / 60.0 % 2 - 1));
        double m = v - c;

        (double r, double g, double b) = (int)(h / 60) switch
        {
            0 => (c, x, 0.0),
            1 => (x, c, 0.0),
            2 => (0.0, c, x),
            3 => (0.0, x, c),
            4 => (x, 0.0, c),
            _ => (c, 0.0, x)
        };

        return new SP.Color((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }
}
