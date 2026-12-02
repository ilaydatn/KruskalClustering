using ScottPlot.WinForms;

namespace KruskalClustering.App.Controls;

/// <summary>
/// Hosts a single ScottPlot chart (Views 1 and 2). Mouse-wheel zoom and drag-to-pan are built into ScottPlot.
/// </summary>
public class PlotView : UserControl
{
    protected FormsPlot Chart { get; } = new() { Dock = DockStyle.Fill };

    public ScottPlot.Plot Plot => Chart.Plot;

    public PlotView()
    {
        Dock = DockStyle.Fill;
        Controls.Add(Chart);
    }

    public void RefreshPlot() => Chart.Refresh();
}
