namespace KruskalClustering.Core;

/// <summary>User-selectable distance metrics, used as edge weights.</summary>
public enum DistanceMetricType
{
    /// <summary>Euclidean (L2): sqrt(dx² + dy²).</summary>
    Euclidean,

    /// <summary>Manhattan (L1): |dx| + |dy|.</summary>
    Manhattan,

    /// <summary>Chebyshev (L∞): max(|dx|, |dy|).</summary>
    Chebyshev
}

public static class DistanceMetrics
{
    public static double Compute(Point2D a, Point2D b, DistanceMetricType metric)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;

        return metric switch
        {
            DistanceMetricType.Euclidean => Math.Sqrt(dx * dx + dy * dy),
            DistanceMetricType.Manhattan => Math.Abs(dx) + Math.Abs(dy),
            DistanceMetricType.Chebyshev => Math.Max(Math.Abs(dx), Math.Abs(dy)),
            _ => throw new ArgumentOutOfRangeException(nameof(metric), metric, "Unknown distance metric.")
        };
    }
}
