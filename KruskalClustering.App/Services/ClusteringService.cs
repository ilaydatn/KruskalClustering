using KruskalClustering.Core;
using KruskalClustering.Core.Data;

namespace KruskalClustering.App.Services;

/// <summary>All user selections from the control panel.</summary>
/// <param name="MaxPoints">Subset limit; null → all points.</param>
public sealed record ClusteringRequest(
    Dataset Dataset,
    int XColumn,
    int YColumn,
    int K,
    DistanceMetricType Metric,
    bool Normalize,
    int? MaxPoints);

/// <summary>All outputs of one run. UI components read only this object, keeping the UI decoupled from the core.</summary>
public sealed class ClusteringSession
{
    public required ClusteringRequest Request { get; init; }

    /// <summary>Points built from the selected X / Y columns, in ORIGINAL (unscaled) coordinates.</summary>
    public required PointSelection Selection { get; init; }

    public required ClusteringResult Result { get; init; }
}

/// <summary>Bridge between the UI and the core algorithm.</summary>
public static class ClusteringService
{
    /// <summary>
    /// Builds points from X / Y and subsamples if requested. Shared by View 1 and clustering so the
    /// plotted and clustered points are always identical. See <see cref="SubsetSampler"/>.
    /// </summary>
    public static PointSelection BuildSelection(Dataset dataset, int xColumn, int yColumn, int? maxPoints)
    {
        PointSelection selection = dataset.CreatePoints(xColumn, yColumn);
        return maxPoints is int limit ? SubsetSampler.Sample(selection, limit) : selection;
    }

    /// <summary>
    /// Builds points, optionally subsamples and scales them, then clusters.
    /// The reported time (<see cref="ClusteringResult.TotalTime"/>) covers only graph build + sort +
    /// Kruskal; parsing, point creation, sampling, scaling and drawing are excluded.
    /// </summary>
    public static ClusteringSession Run(ClusteringRequest request)
    {
        PointSelection selection = BuildSelection(request.Dataset, request.XColumn, request.YColumn, request.MaxPoints);

        if (selection.Points.Count == 0)
            throw new InvalidOperationException("The selected columns contain no rows with valid values.");
        if (request.K < 1 || request.K > selection.Points.Count)
            throw new InvalidOperationException($"k must be between 1 and {selection.Points.Count}.");

        // Scaling affects distances only; plots use original coordinates. Ids are unchanged, so
        // labels map 1:1 to the original points. Min / max come from the clustered points only.
        IReadOnlyList<Point2D> input = request.Normalize
            ? FeatureScaler.MinMaxNormalize(selection.Points)
            : selection.Points;

        ClusteringResult result = KruskalClusterer.Cluster(input, request.K, request.Metric);

        return new ClusteringSession
        {
            Request = request,
            Selection = selection,
            Result = result
        };
    }
}
