namespace KruskalClustering.Core.Data;

/// <summary>
/// A parsed data file. Exposes the raw text table (for display) and numeric columns
/// (for building points). The file is read once; changing X / Y does not re-read it.
/// </summary>
public sealed class Dataset
{
    private readonly string[][] _rawRows;

    /// <summary>_numeric[column][row]; missing or non-numeric cells are NaN. Column-major for per-column access.</summary>
    private readonly double[][] _numeric;

    private readonly ColumnInfo[] _columns;

    /// <summary>File name without extension.</summary>
    public string Name { get; }

    /// <summary>Full source path, or null when parsed from memory.</summary>
    public string? SourcePath { get; }

    /// <summary>Delimiter used (null = runs of whitespace).</summary>
    public char? Delimiter { get; }

    public bool HasHeader { get; }

    /// <summary>Number of data rows (header excluded); shown as the total point count.</summary>
    public int RowCount => _rawRows.Length;

    /// <summary>All columns, including ignored ones.</summary>
    public IReadOnlyList<ColumnInfo> Columns => _columns;

    /// <summary>Columns offered in the X / Y selectors (Feature role only).</summary>
    public IReadOnlyList<ColumnInfo> SelectableColumns => _columns.Where(c => c.IsSelectable).ToArray();

    /// <summary>Automatically ignored columns (label, text, identifier, empty).</summary>
    public IReadOnlyList<ColumnInfo> IgnoredColumns => _columns.Where(c => !c.IsSelectable).ToArray();

    /// <summary>True when more than two numeric features exist and the user must choose.</summary>
    public bool RequiresFeatureSelection => SelectableColumns.Count > 2;

    internal Dataset(string name, string? sourcePath, char? delimiter, bool hasHeader,
                     ColumnInfo[] columns, string[][] rawRows, double[][] numeric)
    {
        Name = name;
        SourcePath = sourcePath;
        Delimiter = delimiter;
        HasHeader = hasHeader;
        _columns = columns;
        _rawRows = rawRows;
        _numeric = numeric;
    }

    /// <summary>Raw cell text; empty if the row is short.</summary>
    public string GetCell(int row, int column)
    {
        string[] r = _rawRows[row];
        return column < r.Length ? r[column] : string.Empty;
    }

    /// <summary>Numeric cell value; NaN if missing or non-numeric.</summary>
    public double GetNumericValue(int row, int column) => _numeric[column][row];

    /// <summary>Finds a column by name (case-insensitive), or null.</summary>
    public ColumnInfo? FindColumn(string name) =>
        _columns.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Default X / Y suggestion: the first two selectable columns.</summary>
    public (ColumnInfo X, ColumnInfo Y)? SuggestDefaultAxes()
    {
        var selectable = SelectableColumns;
        return selectable.Count >= 2 ? (selectable[0], selectable[1]) : null;
    }

    /// <summary>Manually overrides an automatically assigned role. Non-numeric columns cannot become Feature.</summary>
    public void OverrideRole(int columnIndex, ColumnRole role)
    {
        ColumnInfo column = _columns[columnIndex];

        if (role == ColumnRole.Feature && !column.IsNumeric)
            throw new InvalidOperationException($"'{column.Name}' is not numeric and cannot be used as a feature.");

        column.Role = role;
        column.Reason = "Assigned manually by the user.";
    }

    /// <summary>
    /// Builds clustering input points from two columns. Rows missing X or Y are skipped, so point
    /// Ids (0..n-1) may differ from file rows; the mapping is kept in <see cref="PointSelection.SourceRows"/>.
    /// </summary>
    public PointSelection CreatePoints(int xColumn, int yColumn)
    {
        ColumnInfo x = _columns[xColumn];
        ColumnInfo y = _columns[yColumn];

        if (xColumn == yColumn)
            throw new ArgumentException("X and Y must be different columns.");
        if (!x.IsSelectable)
            throw new ArgumentException($"Column '{x.Name}' cannot be used for clustering ({x.Role}).", nameof(xColumn));
        if (!y.IsSelectable)
            throw new ArgumentException($"Column '{y.Name}' cannot be used for clustering ({y.Role}).", nameof(yColumn));

        double[] xs = _numeric[xColumn];
        double[] ys = _numeric[yColumn];

        var points = new List<Point2D>(RowCount);
        var sourceRows = new List<int>(RowCount);

        for (int row = 0; row < RowCount; row++)
        {
            if (double.IsNaN(xs[row]) || double.IsNaN(ys[row]))
                continue;

            // Id = creation order, satisfying Graph.BuildComplete's "Id = index" requirement.
            points.Add(new Point2D(points.Count, xs[row], ys[row]));
            sourceRows.Add(row);
        }

        return new PointSelection(this, x, y, points, sourceRows, RowCount - points.Count);
    }

    public PointSelection CreatePoints(string xColumnName, string yColumnName)
    {
        ColumnInfo x = FindColumn(xColumnName) ?? throw new ArgumentException($"Column not found: {xColumnName}");
        ColumnInfo y = FindColumn(yColumnName) ?? throw new ArgumentException($"Column not found: {yColumnName}");
        return CreatePoints(x.Index, y.Index);
    }
}

/// <summary>Result of an X / Y selection: the points to cluster and their source file rows.</summary>
public sealed class PointSelection
{
    public Dataset Source { get; }
    public ColumnInfo XColumn { get; }
    public ColumnInfo YColumn { get; }

    public IReadOnlyList<Point2D> Points { get; }

    /// <summary>SourceRows[pointId] = row index in the file.</summary>
    public IReadOnlyList<int> SourceRows { get; }

    /// <summary>Rows skipped because X or Y was missing.</summary>
    public int SkippedRowCount { get; }

    /// <summary>Valid point count before subsampling (equals Points.Count when no subset is used).</summary>
    public int AvailablePointCount { get; }

    public bool IsSubset => Points.Count < AvailablePointCount;

    /// <summary>Human-readable description of how the points were selected (shown in the info panel).</summary>
    public string SamplingDescription { get; }

    internal PointSelection(Dataset source, ColumnInfo x, ColumnInfo y,
                            IReadOnlyList<Point2D> points, IReadOnlyList<int> sourceRows, int skipped,
                            int? availablePointCount = null, string? samplingDescription = null)
    {
        Source = source;
        XColumn = x;
        YColumn = y;
        Points = points;
        SourceRows = sourceRows;
        SkippedRowCount = skipped;
        AvailablePointCount = availablePointCount ?? points.Count;
        SamplingDescription = samplingDescription ?? "All points used (no subset).";
    }
}
