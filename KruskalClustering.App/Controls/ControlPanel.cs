using KruskalClustering.App.Rendering;
using KruskalClustering.Core;
using KruskalClustering.Core.Data;

namespace KruskalClustering.App.Controls;

/// <summary>
/// File selection, X / Y columns, k, distance metric, scaling and the Run button.
/// Performs no computation; raises events for the main form.
/// </summary>
public sealed class ControlPanel : UserControl
{
    private const string RunButtonText = "Run Clustering";

    private readonly Button _openButton = new() { Text = "Open File (CSV / TXT)...", Dock = DockStyle.Fill, Height = 32 };
    private readonly Label _fileLabel = new() { Text = "No file selected.", AutoSize = true, MaximumSize = new Size(300, 0) };
    private readonly ComboBox _xCombo = CreateCombo();
    private readonly ComboBox _yCombo = CreateCombo();
    private readonly NumericUpDown _kInput = new() { Minimum = 1, Maximum = 1, Value = 1, Dock = DockStyle.Fill };
    private readonly ComboBox _metricCombo = CreateCombo();
    private readonly ComboBox _limitCombo = CreateCombo();
    private readonly CheckBox _normalizeCheck = new() { Text = "Apply Min-Max scaling", AutoSize = true };
    private readonly Button _runButton = new() { Text = RunButtonText, Dock = DockStyle.Fill, Height = 40, Enabled = false };

    private Dataset? _dataset;

    public event EventHandler<string>? FileSelected;

    /// <summary>Raised when X, Y or the point limit changes.</summary>
    public event EventHandler? AxesChanged;

    public event EventHandler? RunRequested;

    public int XColumn => ((ColumnItem)_xCombo.SelectedItem!).Column.Index;
    public int YColumn => ((ColumnItem)_yCombo.SelectedItem!).Column.Index;
    public int K => (int)_kInput.Value;
    public DistanceMetricType Metric => ((MetricItem)_metricCombo.SelectedItem!).Metric;
    public bool Normalize => _normalizeCheck.Checked;

    /// <summary>Selected point limit; null for "All".</summary>
    public int? MaxPoints => ((LimitItem)_limitCombo.SelectedItem!).Limit;

    /// <summary>True when two different valid columns are selected for X and Y.</summary>
    public bool HasValidAxes =>
        _xCombo.SelectedItem is ColumnItem x && _yCombo.SelectedItem is ColumnItem y && x.Column.Index != y.Column.Index;

    public ControlPanel()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(8);

        foreach (DistanceMetricType m in Enum.GetValues<DistanceMetricType>())
            _metricCombo.Items.Add(new MetricItem(m));
        _metricCombo.SelectedIndex = 0;

        // Point counts for the running-time comparison; subsets use seeded random sampling (see SubsetSampler).
        foreach (int? limit in new int?[] { null, 100, 250, 500, 1000 })
            _limitCombo.Items.Add(new LimitItem(limit));
        _limitCombo.SelectedIndex = 0;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        AddFullRow(layout, _openButton);
        AddFullRow(layout, _fileLabel);
        AddRow(layout, "X axis:", _xCombo);
        AddRow(layout, "Y axis:", _yCombo);
        AddRow(layout, "Point limit:", _limitCombo);
        AddRow(layout, "Clusters (k):", _kInput);
        AddRow(layout, "Distance metric:", _metricCombo);
        AddFullRow(layout, _normalizeCheck);
        AddFullRow(layout, _runButton);

        var group = new GroupBox { Text = "Control Panel", Dock = DockStyle.Fill, Padding = new Padding(8) };
        group.Controls.Add(layout);
        Controls.Add(group);

        _openButton.Click += (_, _) => OpenFile();
        _xCombo.SelectedIndexChanged += (_, _) => OnAxesChanged();
        _yCombo.SelectedIndexChanged += (_, _) => OnAxesChanged();
        _limitCombo.SelectedIndexChanged += (_, _) => OnAxesChanged();
        _runButton.Click += (_, _) => RunRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Fills the X / Y lists with <see cref="Dataset.SelectableColumns"/> only, so label, text
    /// and identifier columns are never offered.
    /// </summary>
    public void BindDataset(Dataset dataset)
    {
        _dataset = dataset;
        _fileLabel.Text = $"{dataset.Name}  ({dataset.RowCount} rows, {dataset.SelectableColumns.Count} numeric features)";

        _xCombo.BeginUpdate();
        _yCombo.BeginUpdate();
        _xCombo.Items.Clear();
        _yCombo.Items.Clear();

        foreach (ColumnInfo column in dataset.SelectableColumns)
        {
            _xCombo.Items.Add(new ColumnItem(column));
            _yCombo.Items.Add(new ColumnItem(column));
        }

        if (_xCombo.Items.Count >= 2)
        {
            _xCombo.SelectedIndex = 0;
            _yCombo.SelectedIndex = 1;
        }

        _xCombo.EndUpdate();
        _yCombo.EndUpdate();

        // 1 ≤ k ≤ n
        _kInput.Maximum = Math.Max(1, dataset.RowCount);
        _kInput.Value = Math.Min(Math.Max(_kInput.Value, Math.Min(3, _kInput.Maximum)), _kInput.Maximum);

        UpdateRunButton();
    }

    /// <summary>Caps k at the number of valid points for the current X / Y.</summary>
    public void SetPointCount(int pointCount)
    {
        _kInput.Maximum = Math.Max(1, pointCount);
    }

    public void SetBusy(bool busy)
    {
        _openButton.Enabled = !busy;
        _runButton.Text = busy ? "Running..." : RunButtonText;
        if (busy) _runButton.Enabled = false;
        else UpdateRunButton();
    }

    private void OpenFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select a data file",
            Filter = "Data files|" + string.Join(";", DataParser.SupportedExtensions.Select(e => "*" + e)) +
                     "|All files|*.*"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
            FileSelected?.Invoke(this, dialog.FileName);
    }

    private void OnAxesChanged()
    {
        UpdateRunButton();
        if (HasValidAxes) AxesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateRunButton() => _runButton.Enabled = _dataset is not null && HasValidAxes;

    private static ComboBox CreateCombo() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

    private static void AddRow(TableLayoutPanel layout, string caption, Control control)
    {
        int row = layout.RowCount++;
        layout.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, row);
        layout.Controls.Add(control, 1, row);
    }

    private static void AddFullRow(TableLayoutPanel layout, Control control)
    {
        int row = layout.RowCount++;
        layout.Controls.Add(control, 0, row);
        layout.SetColumnSpan(control, 2);
    }

    private sealed record ColumnItem(ColumnInfo Column)
    {
        public override string ToString() => Column.Name;
    }

    private sealed record LimitItem(int? Limit)
    {
        public override string ToString() => Limit is int n ? $"{n} points (random subset)" : "All";
    }

    private sealed record MetricItem(DistanceMetricType Metric)
    {
        public override string ToString() => PlotRenderer.Describe(Metric);
    }
}
