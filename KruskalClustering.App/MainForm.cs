using KruskalClustering.App.Controls;
using KruskalClustering.App.Rendering;
using KruskalClustering.App.Services;
using KruskalClustering.Core.Data;

namespace KruskalClustering.App;

/// <summary>
/// Main window. Lays out the components and wires the flow:
/// ControlPanel (request) → ClusteringService (compute) → views + InfoPanel (result).
/// </summary>
public sealed class MainForm : Form
{
    private readonly ControlPanel _controlPanel = new();
    private readonly InfoPanel _infoPanel = new();
    private readonly DataTableView _tableView = new();
    private readonly PlotView _originalView = new();
    private readonly PlotView _clusterView = new();
    private readonly GraphView _graphView = new();
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };

    private Dataset? _dataset;

    public MainForm()
    {
        Text = "Kruskal-Based Graph Clustering";
        MinimumSize = new Size(1000, 650);
        Size = new Size(1360, 820);
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();
        WireEvents();
        ShowPlaceholders("Select a data file to begin.");
    }

    private void BuildLayout()
    {
        var left = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            FixedPanel = FixedPanel.Panel1,
        };
        left.Panel1.Controls.Add(_controlPanel);
        left.Panel2.Controls.Add(_infoPanel);

        AddTab("Data Table", _tableView);
        AddTab("1. Original Data", _originalView);
        AddTab("2. Clustering Result", _clusterView);
        AddTab("3. Graph View", _graphView);

        var main = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            FixedPanel = FixedPanel.Panel1,
        };
        main.Panel1.Controls.Add(left);
        main.Panel2.Controls.Add(_tabs);
        Controls.Add(main);

        // Splitter distances can only be set once the controls have been sized.
        Load += (_, _) =>
        {
            main.SplitterDistance = 360;
            left.SplitterDistance = 370;
        };
    }

    private void AddTab(string title, Control content)
    {
        var page = new TabPage(title);
        page.Controls.Add(content);
        _tabs.TabPages.Add(page);
    }

    private void WireEvents()
    {
        _controlPanel.FileSelected += async (_, path) => await LoadFileAsync(path);
        _controlPanel.AxesChanged += (_, _) => RenderOriginalView();
        _controlPanel.RunRequested += async (_, _) => await RunClusteringAsync();
    }

    /// <summary>Parses the file on a background thread and binds all components. Not included in algorithm time.</summary>
    private async Task LoadFileAsync(string path)
    {
        _controlPanel.SetBusy(true);
        try
        {
            Dataset dataset = await Task.Run(() => DataParser.ParseFile(path));
            _dataset = dataset;

            _tableView.BindDataset(dataset);
            _controlPanel.BindDataset(dataset);

            if (dataset.SelectableColumns.Count < 2)
            {
                ShowPlaceholders("This file does not have at least two numeric features for clustering.");
                _infoPanel.ShowDataset(dataset, null);
                MessageBox.Show(this, "The file does not contain at least two numeric columns that can be used as X and Y.",
                                "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            _tabs.SelectedIndex = 1;
        }
        catch (Exception ex)
        {
            ShowError("Could not read file", ex);
        }
        finally
        {
            _controlPanel.SetBusy(false);
        }
    }

    /// <summary>Draws View 1 for the current X / Y and clears Views 2 and 3, which belong to the old axes.</summary>
    private void RenderOriginalView()
    {
        if (_dataset is null || !_controlPanel.HasValidAxes) return;

        try
        {
            PointSelection selection = ClusteringService.BuildSelection(
                _dataset, _controlPanel.XColumn, _controlPanel.YColumn, _controlPanel.MaxPoints);
            _controlPanel.SetPointCount(selection.Points.Count);

            PlotRenderer.RenderOriginal(_originalView.Plot, selection);
            _originalView.RefreshPlot();

            ClearResultViews("Click \"Run Clustering\" to see the clusters.");
            _infoPanel.ShowDataset(_dataset, selection);
        }
        catch (Exception ex)
        {
            ShowError("Could not create points", ex);
        }
    }

    /// <summary>Runs clustering in the background, then updates the views, table and info panel.</summary>
    private async Task RunClusteringAsync()
    {
        if (_dataset is null || !_controlPanel.HasValidAxes) return;

        var request = new ClusteringRequest(
            _dataset,
            _controlPanel.XColumn,
            _controlPanel.YColumn,
            _controlPanel.K,
            _controlPanel.Metric,
            _controlPanel.Normalize,
            _controlPanel.MaxPoints);

        _controlPanel.SetBusy(true);
        UseWaitCursor = true;
        try
        {
            ClusteringSession session = await Task.Run(() => ClusteringService.Run(request));

            PlotRenderer.RenderClusters(_clusterView.Plot, session);
            _clusterView.RefreshPlot();
            _graphView.Render(session);
            _tableView.ShowClusters(session);
            _infoPanel.ShowResult(session);

            _tabs.SelectedIndex = 2;
        }
        catch (Exception ex)
        {
            ShowError("Clustering failed", ex);
        }
        finally
        {
            UseWaitCursor = false;
            _controlPanel.SetBusy(false);
        }
    }

    private void ShowPlaceholders(string message)
    {
        PlotRenderer.RenderPlaceholder(_originalView.Plot, message);
        _originalView.RefreshPlot();
        ClearResultViews(message);
    }

    private void ClearResultViews(string message)
    {
        PlotRenderer.RenderPlaceholder(_clusterView.Plot, message);
        _clusterView.RefreshPlot();
        _graphView.Clear(message);
    }

    private void ShowError(string title, Exception ex) =>
        MessageBox.Show(this, ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
}
