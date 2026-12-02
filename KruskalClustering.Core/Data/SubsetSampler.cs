namespace KruskalClustering.Core.Data;

/// <summary>
/// Selects a fixed-size subset from large datasets.
///
/// Method: simple random sampling without replacement with a fixed seed (42), via a partial
/// Fisher–Yates shuffle. Chosen indices are then sorted to keep the original file order, and
/// Ids are renumbered 0..N-1.
///
/// Random rather than "first N rows" because many benchmark / UCI files are sorted by class,
/// so taking the first N rows would drop whole clusters. The fixed seed makes subsets, timings
/// and results reproducible.
///
/// Complexity: O(n + N log N) time, O(n) memory.
/// </summary>
public static class SubsetSampler
{
    public const int DefaultSeed = 42;

    /// <summary>Selects at most <paramref name="maxPoints"/> points; returns the input unchanged if already within the limit.</summary>
    public static PointSelection Sample(PointSelection selection, int maxPoints, int seed = DefaultSeed)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (maxPoints < 1)
            throw new ArgumentOutOfRangeException(nameof(maxPoints), "Point limit must be at least 1.");

        int n = selection.Points.Count;
        if (maxPoints >= n)
            return selection;

        var indices = new int[n];
        for (int i = 0; i < n; i++) indices[i] = i;

        // Partial Fisher–Yates: only the first maxPoints slots are shuffled, so
        // indices[0..maxPoints) ends up holding distinct, uniformly random indices.
        var rng = new Random(seed);
        for (int i = 0; i < maxPoints; i++)
        {
            int j = rng.Next(i, n);
            (indices[i], indices[j]) = (indices[j], indices[i]);
        }

        // Preserve original file order.
        int[] chosen = indices[..maxPoints];
        Array.Sort(chosen);

        // Renumber Ids 0..N-1; SourceRows still maps each point to its file row.
        var points = new Point2D[maxPoints];
        var sourceRows = new int[maxPoints];
        for (int newId = 0; newId < maxPoints; newId++)
        {
            Point2D p = selection.Points[chosen[newId]];
            points[newId] = new Point2D(newId, p.X, p.Y);
            sourceRows[newId] = selection.SourceRows[chosen[newId]];
        }

        string description =
            $"Subset: {maxPoints} of {n} valid points selected by simple random sampling " +
            $"without replacement with a fixed seed (seed = {seed}, partial Fisher–Yates). " +
            "Points keep their original file order.";

        return new PointSelection(selection.Source, selection.XColumn, selection.YColumn,
                                  points, sourceRows, selection.SkippedRowCount, n, description);
    }
}
