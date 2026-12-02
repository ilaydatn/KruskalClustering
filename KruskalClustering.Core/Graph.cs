namespace KruskalClustering.Core;

/// <summary>
/// Points (nodes) and pairwise distances (edges), stored as an edge list. Kruskal only needs
/// to scan edges in sorted order, so no adjacency structure is kept.
/// </summary>
public sealed class Graph
{
    private readonly Point2D[] _nodes;
    private readonly Edge[] _edges;

    /// <summary>Nodes; the i-th node has Id i.</summary>
    public IReadOnlyList<Point2D> Nodes => _nodes;

    public IReadOnlyList<Edge> Edges => _edges;

    public int NodeCount => _nodes.Length;

    /// <summary>Edge count (m = n(n-1)/2 for a complete graph).</summary>
    public int EdgeCount => _edges.Length;

    public DistanceMetricType Metric { get; }

    private Graph(Point2D[] nodes, Edge[] edges, DistanceMetricType metric)
    {
        _nodes = nodes;
        _edges = edges;
        Metric = metric;
    }

    /// <summary>
    /// Builds a complete graph (one edge per pair of points) so Kruskal sees every candidate edge.
    /// Time O(n²), memory O(n²) (≈ 8 MB for n = 1,000).
    /// </summary>
    /// <param name="points">Ids must be 0..n-1 in order.</param>
    public static Graph BuildComplete(IReadOnlyList<Point2D> points, DistanceMetricType metric)
    {
        ArgumentNullException.ThrowIfNull(points);

        int n = points.Count;
        var nodes = new Point2D[n];

        // The Disjoint Set addresses nodes by array index, so Id must equal index.
        for (int i = 0; i < n; i++)
        {
            if (points[i].Id != i)
                throw new ArgumentException(
                    $"Point Ids must be consecutive starting from 0. Found Id = {points[i].Id} at index {i}.",
                    nameof(points));
            nodes[i] = points[i];
        }

        long edgeCountLong = (long)n * (n - 1) / 2;
        if (edgeCountLong > Array.MaxLength)
            throw new ArgumentException($"Point count ({n}) is too large for a complete graph.", nameof(points));

        var edges = new Edge[edgeCountLong];
        int index = 0;

        // j > i visits each unordered pair exactly once.
        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                double w = DistanceMetrics.Compute(nodes[i], nodes[j], metric);
                edges[index++] = new Edge(i, j, w);
            }
        }

        return new Graph(nodes, edges, metric);
    }
}
