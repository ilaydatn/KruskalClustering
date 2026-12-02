using System.Diagnostics;

namespace KruskalClustering.Core;

/// <summary>
/// Kruskal's algorithm adapted to k-clustering (single-linkage / maximum-spacing k-clustering).
///
/// Standard Kruskal picks the lightest edge joining two different components until n - 1 edges
/// form the MST. The only change here is the stop condition: each merge reduces the component
/// count by one, so stopping after n - k merges leaves exactly k clusters. This equals building
/// the full MST and deleting its k - 1 heaviest edges.
///
/// Complexity (n points, m = n(n-1)/2 edges):
///   graph build O(n²), sort O(m log m) = O(n² log n) (dominant), Union-Find loop O(m · α(n)).
///   Total: O(n² log n) time, O(n²) memory.
/// </summary>
public static class KruskalClusterer
{
    /// <summary>Builds the complete graph and clusters it into k groups. Graph build time is included.</summary>
    public static ClusteringResult Cluster(IReadOnlyList<Point2D> points, int k, DistanceMetricType metric)
    {
        ArgumentNullException.ThrowIfNull(points);
        ValidateK(points.Count, k);

        var sw = Stopwatch.StartNew();
        Graph graph = Graph.BuildComplete(points, metric);
        sw.Stop();

        return Cluster(graph, k, sw.Elapsed);
    }

    /// <summary>Clusters a pre-built graph (avoids rebuilding it when trying several k values).</summary>
    public static ClusteringResult Cluster(Graph graph, int k) => Cluster(graph, k, TimeSpan.Zero);

    private static ClusteringResult Cluster(Graph graph, int k, TimeSpan graphBuildTime)
    {
        ArgumentNullException.ThrowIfNull(graph);

        int n = graph.NodeCount;
        ValidateK(n, k);

        // Step 1: sort a copy of the edges by weight (see Edge.CompareTo).
        var sw = Stopwatch.StartNew();

        var sortedEdges = new Edge[graph.EdgeCount];
        for (int i = 0; i < sortedEdges.Length; i++)
        {
            sortedEdges[i] = graph.Edges[i];
        }
        Array.Sort(sortedEdges);

        sw.Stop();
        TimeSpan sortTime = sw.Elapsed;

        // Step 2: every point starts in its own cluster.
        sw.Restart();

        var dsu = new DisjointSet(n);
        int targetMerges = n - k;
        var selectedEdges = new List<Edge>(targetMerges);

        // Step 3: greedy loop. Stop once k clusters remain (n - k merges) instead of n - 1.
        int edgeIndex = 0;
        while (dsu.SetCount > k && edgeIndex < sortedEdges.Length)
        {
            Edge e = sortedEdges[edgeIndex++];

            // Union returns false if the endpoints are already connected (cycle), so the edge is skipped.
            if (dsu.Union(e.Source, e.Target))
            {
                selectedEdges.Add(e);
            }
        }

        // Step 4: spacing = the next edge that would have merged two clusters.
        // Connected (not Union) is used so the clusters stay unchanged.
        double? spacing = null;
        for (; edgeIndex < sortedEdges.Length; edgeIndex++)
        {
            Edge e = sortedEdges[edgeIndex];
            if (!dsu.Connected(e.Source, e.Target))
            {
                spacing = e.Weight;
                break;
            }
        }

        // Step 5: map arbitrary root indices to labels 0..k-1 in order of first appearance.
        var labels = new int[n];
        var clusterSizes = new int[k];
        var rootToLabel = new int[n];
        Array.Fill(rootToLabel, -1);
        int nextLabel = 0;

        for (int i = 0; i < n; i++)
        {
            int root = dsu.Find(i);
            if (rootToLabel[root] == -1)
            {
                rootToLabel[root] = nextLabel++;
            }

            int label = rootToLabel[root];
            labels[i] = label;
            clusterSizes[label]++;
        }

        sw.Stop();

        return new ClusteringResult
        {
            Labels = labels,
            ClusterSizes = clusterSizes,
            SelectedEdges = selectedEdges,
            Spacing = spacing,
            TotalEdgeCount = graph.EdgeCount,
            Metric = graph.Metric,
            GraphBuildTime = graphBuildTime,
            SortTime = sortTime,
            KruskalTime = sw.Elapsed
        };
    }

    /// <summary>Enforces 1 ≤ k ≤ n.</summary>
    private static void ValidateK(int n, int k)
    {
        if (n == 0)
            throw new ArgumentException("There must be at least one point to cluster.");
        if (k < 1 || k > n)
            throw new ArgumentOutOfRangeException(nameof(k), $"k must be between 1 and the number of points ({n}); got {k}.");
    }
}
