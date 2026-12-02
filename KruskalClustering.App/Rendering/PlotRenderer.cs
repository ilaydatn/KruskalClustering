using KruskalClustering.App.Services;
using KruskalClustering.Core;
using KruskalClustering.Core.Data;
using SP = ScottPlot;

namespace KruskalClustering.App.Rendering;

/// <summary>Drawing logic for the three views. Draws onto a ScottPlot <see cref="SP.Plot"/> only.</summary>
public static class PlotRenderer
{
    private const float PointSize = 5f;

    /// <summary>View 1 — Original data: all points in a single colour.</summary>
    public static void RenderOriginal(SP.Plot plot, PointSelection selection)
    {
        plot.Clear();

        var (xs, ys) = ToArrays(selection.Points);
        AddPoints(plot, xs, ys, ClusterPalette.Neutral, label: null);

        Decorate(plot, $"Original Data — {selection.Source.Name} (n = {xs.Length})", selection);
        plot.HideLegend();
    }

    /// <summary>View 2 — Clustering result: one scatter layer per cluster, with sizes in the legend.</summary>
    public static void RenderClusters(SP.Plot plot, ClusteringSession session)
    {
        plot.Clear();

        IReadOnlyList<Point2D> points = session.Selection.Points;
        ClusteringResult result = session.Result;

        foreach (int cluster in Enumerable.Range(0, result.K))
        {
            var (xs, ys) = ToArrays(points, result.Labels, cluster);
            AddPoints(plot, xs, ys, ClusterPalette.Get(cluster),
                      label: $"Cluster {cluster + 1} ({result.ClusterSizes[cluster]})");
        }

        Decorate(plot, $"Clustering Result — k = {result.K}, {Describe(session.Request.Metric)}", session.Selection);

        // Hide the legend when it would cover the chart.
        if (result.K <= 20) plot.ShowLegend(SP.Edge.Right);
        else plot.HideLegend();
    }

    /// <summary>
    /// View 3 — Graph: points plus Kruskal's selected edges. Edge plottables are returned so
    /// the caller can toggle <c>IsVisible</c> without redrawing.
    /// </summary>
    public static IReadOnlyList<SP.Plottables.LinePlot> RenderGraph(SP.Plot plot, ClusteringSession session, bool showEdges)
    {
        plot.Clear();

        IReadOnlyList<Point2D> points = session.Selection.Points;
        ClusteringResult result = session.Result;
        var edgePlots = new List<SP.Plottables.LinePlot>(result.SelectedEdges.Count);

        // Edges are added first so they render beneath the points. Both endpoints of a
        // selected edge always share a cluster, so the edge takes that cluster's colour.
        foreach (Edge e in result.SelectedEdges)
        {
            Point2D a = points[e.Source];
            Point2D b = points[e.Target];

            var line = plot.Add.Line(a.X, a.Y, b.X, b.Y);
            line.LineWidth = 1.2f;
            line.LineColor = ClusterPalette.Get(result.Labels[e.Source]).WithAlpha(0.75);
            line.MarkerSize = 0;
            line.IsVisible = showEdges;
            edgePlots.Add(line);
        }

        foreach (int cluster in Enumerable.Range(0, result.K))
        {
            var (xs, ys) = ToArrays(points, result.Labels, cluster);
            AddPoints(plot, xs, ys, ClusterPalette.Get(cluster), label: null);
        }

        Decorate(plot, $"Graph View — {result.SelectedEdges.Count} edges (n − k)", session.Selection);
        plot.HideLegend();

        return edgePlots;
    }

    public static void RenderPlaceholder(SP.Plot plot, string message)
    {
        plot.Clear();
        plot.Title(message);
        plot.HideLegend();
    }

    private static void AddPoints(SP.Plot plot, double[] xs, double[] ys, SP.Color color, string? label)
    {
        if (xs.Length == 0) return;

        // LineWidth = 0 draws markers only (Scatter connects points by default).
        var scatter = plot.Add.Scatter(xs, ys, color);
        scatter.LineWidth = 0;
        scatter.MarkerSize = PointSize;
        if (label is not null) scatter.LegendText = label;
    }

    private static void Decorate(SP.Plot plot, string title, PointSelection selection)
    {
        plot.Title(title);
        plot.XLabel(selection.XColumn.Name);
        plot.YLabel(selection.YColumn.Name);
        plot.Axes.AutoScale();
    }

    private static (double[] Xs, double[] Ys) ToArrays(IReadOnlyList<Point2D> points)
    {
        var xs = new double[points.Count];
        var ys = new double[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            xs[i] = points[i].X;
            ys[i] = points[i].Y;
        }
        return (xs, ys);
    }

    /// <summary>Coordinates of the points belonging to the given cluster.</summary>
    private static (double[] Xs, double[] Ys) ToArrays(IReadOnlyList<Point2D> points, int[] labels, int cluster)
    {
        var xs = new List<double>();
        var ys = new List<double>();
        for (int i = 0; i < points.Count; i++)
        {
            if (labels[i] != cluster) continue;
            xs.Add(points[i].X);
            ys.Add(points[i].Y);
        }
        return (xs.ToArray(), ys.ToArray());
    }

    public static string Describe(DistanceMetricType metric) => metric switch
    {
        DistanceMetricType.Euclidean => "Euclidean",
        DistanceMetricType.Manhattan => "Manhattan",
        DistanceMetricType.Chebyshev => "Chebyshev",
        _ => metric.ToString()
    };
}
