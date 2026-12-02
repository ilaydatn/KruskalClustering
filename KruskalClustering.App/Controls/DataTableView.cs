using KruskalClustering.App.Services;
using KruskalClustering.Core.Data;

namespace KruskalClustering.App.Controls;

/// <summary>
/// Shows the loaded dataset as a table; after clustering a "Cluster" column is appended.
/// Uses VirtualMode so cells are read from the Dataset on demand.
/// </summary>
public sealed class DataTableView : UserControl
{
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        VirtualMode = true,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersWidth = 60,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
    };

    private Dataset? _dataset;

    /// <summary>rowToCluster[row] = 1-based cluster number; 0 for skipped rows.</summary>
    private int[]? _rowToCluster;

    public DataTableView()
    {
        Dock = DockStyle.Fill;
        Controls.Add(_grid);
        _grid.CellValueNeeded += OnCellValueNeeded;
        _grid.RowPostPaint += OnRowPostPaint;
    }

    public void BindDataset(Dataset dataset)
    {
        _dataset = dataset;
        _rowToCluster = null;

        _grid.Columns.Clear();
        foreach (ColumnInfo column in dataset.Columns)
        {
            // Ignored columns stay visible but greyed out, with their role in the header.
            string header = column.IsSelectable ? column.Name : $"{column.Name} ({column.Role}, ignored)";
            var gridColumn = new DataGridViewTextBoxColumn { HeaderText = header, SortMode = DataGridViewColumnSortMode.NotSortable };
            if (!column.IsSelectable) gridColumn.DefaultCellStyle.ForeColor = Color.Gray;
            _grid.Columns.Add(gridColumn);
        }

        _grid.RowCount = dataset.RowCount;
        _grid.Invalidate();
    }

    public void ShowClusters(ClusteringSession session)
    {
        if (_dataset is null) return;

        _rowToCluster = new int[_dataset.RowCount];
        for (int pointId = 0; pointId < session.Selection.SourceRows.Count; pointId++)
        {
            int row = session.Selection.SourceRows[pointId];
            _rowToCluster[row] = session.Result.Labels[pointId] + 1;
        }

        if (_grid.Columns.Count == _dataset.Columns.Count)
        {
            var clusterColumn = new DataGridViewTextBoxColumn { HeaderText = "Cluster", SortMode = DataGridViewColumnSortMode.NotSortable };
            clusterColumn.DefaultCellStyle.Font = new Font(_grid.Font, FontStyle.Bold);
            _grid.Columns.Add(clusterColumn);
        }

        _grid.Invalidate();
    }

    private void OnCellValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (_dataset is null) return;

        if (e.ColumnIndex < _dataset.Columns.Count)
            e.Value = _dataset.GetCell(e.RowIndex, e.ColumnIndex);
        else if (_rowToCluster is not null)
            e.Value = _rowToCluster[e.RowIndex] == 0 ? "—" : _rowToCluster[e.RowIndex].ToString();
    }

    /// <summary>Draws 1-based row numbers in the row headers.</summary>
    private void OnRowPostPaint(object? sender, DataGridViewRowPostPaintEventArgs e)
    {
        string text = (e.RowIndex + 1).ToString();
        var bounds = new Rectangle(e.RowBounds.Left, e.RowBounds.Top, _grid.RowHeadersWidth - 4, e.RowBounds.Height);
        TextRenderer.DrawText(e.Graphics, text, _grid.Font, bounds, SystemColors.ControlText,
                              TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
    }
}
