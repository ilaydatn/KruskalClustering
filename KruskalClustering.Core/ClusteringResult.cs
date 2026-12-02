namespace KruskalClustering.Core;

/// <summary>
/// Output of Kruskal-based clustering: memberships, cluster sizes, selected edges and timings.
/// </summary>
public sealed class ClusteringResult
{
    /// <summary>Labels[i] = cluster index (0..k-1) of point i.</summary>
    public required int[] Labels { get; init; }

    /// <summary>ClusterSizes[c] = number of points in cluster c.</summary>
    public required int[] ClusterSizes { get; init; }

    /// <summary>Edges chosen by the greedy algorithm (n - k of them). For k = 1 this is the full MST.</summary>
    public required IReadOnlyList<Edge> SelectedEdges { get; init; }

    /// <summary>
    /// Spacing: weight of the shortest edge joining two different clusters. Stopping Kruskal
    /// after n - k merges maximises this value. Null when k = 1.
    /// </summary>
    public double? Spacing { get; init; }

    public int K => ClusterSizes.Length;

    public int PointCount => Labels.Length;

    /// <summary>Total edges in the graph (n(n-1)/2 for a complete graph).</summary>
    public int TotalEdgeCount { get; init; }

    public DistanceMetricType Metric { get; init; }

    public TimeSpan GraphBuildTime { get; init; }

    public TimeSpan SortTime { get; init; }

    /// <summary>Time spent on Union-Find edge selection and labelling.</summary>
    public TimeSpan KruskalTime { get; init; }

    /// <summary>Total algorithm time. Excludes file loading and drawing.</summary>
    public TimeSpan TotalTime => GraphBuildTime + SortTime + KruskalTime;

    /// <summary>Returns the point Ids belonging to the given cluster.</summary>
    public IReadOnlyList<int> MembersOf(int cluster)
    {
        if ((uint)cluster >= (uint)K)
            throw new ArgumentOutOfRangeException(nameof(cluster));

        var members = new List<int>(ClusterSizes[cluster]);
        for (int i = 0; i < Labels.Length; i++)
        {
            if (Labels[i] == cluster) members.Add(i);
        }
        return members;
    }
}
