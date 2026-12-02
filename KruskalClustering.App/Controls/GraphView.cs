using KruskalClustering.App.Rendering;
using KruskalClustering.App.Services;
using SP = ScottPlot;

namespace KruskalClustering.App.Controls;

/// <summary>
/// View 3 — Graph view, with a checkbox that shows / hides the selected edges
/// by toggling visibility rather than redrawing.
/// </summary>
public sealed class GraphView : PlotView
{
    private readonly CheckBox _showEdges = new()
    {
        Text = "Show edges selected by Kruskal",
        Checked = true,
        AutoSize = true,
        Margin = new Padding(8, 6, 8, 6)
    };

    private IReadOnlyList<SP.Plottables.LinePlot> _edges = Array.Empty<SP.Plottables.LinePlot>();

    public GraphView()
    {
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        toolbar.Controls.Add(_showEdges);
        Controls.Add(toolbar);

        // The Fill-docked chart must be laid out after the Top-docked toolbar.
        Chart.BringToFront();

        _showEdges.CheckedChanged += (_, _) => ApplyEdgeVisibility();
    }

    public void Render(ClusteringSession session)
    {
        _edges = PlotRenderer.RenderGraph(Plot, session, _showEdges.Checked);
        RefreshPlot();
    }

    public void Clear(string message)
    {
        _edges = Array.Empty<SP.Plottables.LinePlot>();
        PlotRenderer.RenderPlaceholder(Plot, message);
        RefreshPlot();
    }

    private void ApplyEdgeVisibility()
    {
        foreach (var line in _edges)
            line.IsVisible = _showEdges.Checked;
        RefreshPlot();
    }
}
