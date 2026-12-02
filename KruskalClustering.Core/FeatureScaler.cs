namespace KruskalClustering.Core;

/// <summary>
/// Optional feature scaling. Without it, the feature with the larger range dominates the
/// distance (e.g. Old Faithful: duration ≈ 1.6–5.1 min vs. waiting time ≈ 43–96 min).
/// </summary>
public static class FeatureScaler
{
    /// <summary>
    /// Scales each axis to [0, 1] via (x - min) / (max - min); Ids are preserved.
    /// A constant axis (max = min) maps to 0. O(n).
    /// </summary>
    public static IReadOnlyList<Point2D> MinMaxNormalize(IReadOnlyList<Point2D> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count == 0) return Array.Empty<Point2D>();

        double minX = double.MaxValue, maxX = double.MinValue;
        double minY = double.MaxValue, maxY = double.MinValue;

        foreach (var p in points)
        {
            if (p.X < minX) minX = p.X;
            if (p.X > maxX) maxX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.Y > maxY) maxY = p.Y;
        }

        double rangeX = maxX - minX;
        double rangeY = maxY - minY;

        var result = new Point2D[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            var p = points[i];
            double nx = rangeX > 0 ? (p.X - minX) / rangeX : 0.0;
            double ny = rangeY > 0 ? (p.Y - minY) / rangeY : 0.0;
            result[i] = new Point2D(p.Id, nx, ny);
        }

        return result;
    }
}
