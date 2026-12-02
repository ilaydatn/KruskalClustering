namespace KruskalClustering.Core;

/// <summary>
/// Undirected weighted edge. A struct so the ~500,000 edges of a 1,000-point complete graph
/// are stored contiguously without per-edge heap allocations.
/// </summary>
public readonly struct Edge : IComparable<Edge>
{
    /// <summary>Lower-numbered endpoint (always Source &lt; Target).</summary>
    public int Source { get; }

    public int Target { get; }

    /// <summary>Distance between the two points.</summary>
    public double Weight { get; }

    public Edge(int source, int target, double weight)
    {
        if (source == target)
            throw new ArgumentException("A node cannot be connected to itself (self-loop).");

        // Normalise (u, v) and (v, u) to one representation.
        if (source < target)
        {
            Source = source;
            Target = target;
        }
        else
        {
            Source = target;
            Target = source;
        }

        Weight = weight;
    }

    /// <summary>Orders by weight; ties are broken by endpoints so results are reproducible.</summary>
    public int CompareTo(Edge other)
    {
        int byWeight = Weight.CompareTo(other.Weight);
        if (byWeight != 0) return byWeight;

        int bySource = Source.CompareTo(other.Source);
        if (bySource != 0) return bySource;

        return Target.CompareTo(other.Target);
    }

    public override string ToString() => $"({Source} - {Target}, w = {Weight:F4})";
}
