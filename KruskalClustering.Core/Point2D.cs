namespace KruskalClustering.Core;

/// <summary>A graph node: one data point built from the two user-selected numeric columns.</summary>
public sealed class Point2D
{
    /// <summary>Zero-based index; also the Disjoint Set index and edge endpoint (O(1) lookup).</summary>
    public int Id { get; }

    public double X { get; }

    public double Y { get; }

    public Point2D(int id, double x, double y)
    {
        if (id < 0)
            throw new ArgumentOutOfRangeException(nameof(id), "Node Id cannot be negative.");

        Id = id;
        X = x;
        Y = y;
    }

    public override string ToString() => $"P{Id}({X}, {Y})";
}
