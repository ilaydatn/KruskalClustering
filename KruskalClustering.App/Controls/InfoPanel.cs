using System.Text;
using KruskalClustering.App.Rendering;
using KruskalClustering.App.Services;
using KruskalClustering.Core;
using KruskalClustering.Core.Data;

namespace KruskalClustering.App.Controls;

/// <summary>
/// Shows point count, k, cluster sizes and algorithm time. The time covers only the core
/// algorithm (see ClusteringService.Run), not file loading or drawing.
/// </summary>
public sealed class InfoPanel : UserControl
{
    private readonly TextBox _text = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
        Font = new Font(FontFamily.GenericMonospace, 9.5f),
        BackColor = SystemColors.Window
    };

    public InfoPanel()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(8);

        var group = new GroupBox { Text = "Information", Dock = DockStyle.Fill, Padding = new Padding(8) };
        group.Controls.Add(_text);
        Controls.Add(group);

        _text.Text = "Select a data file.";
    }

    /// <summary>Dataset summary shown after loading, before clustering.</summary>
    public void ShowDataset(Dataset dataset, PointSelection? selection)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Dataset         : {dataset.Name}");
        sb.AppendLine($"Total points    : {dataset.RowCount}");
        if (selection is not null && selection.SkippedRowCount > 0)
            sb.AppendLine($"Usable points   : {selection.AvailablePointCount} ({selection.SkippedRowCount} rows with missing values skipped)");
        if (selection is not null)
            AppendSampling(sb, selection);

        sb.AppendLine();
        sb.AppendLine("Ignored columns:");
        if (dataset.IgnoredColumns.Count == 0)
            sb.AppendLine("  (none)");
        foreach (ColumnInfo c in dataset.IgnoredColumns)
            sb.AppendLine($"  - {c.Name} [{c.Role}]");

        _text.Text = sb.ToString();
    }

    public void ShowResult(ClusteringSession session)
    {
        ClusteringResult r = session.Result;
        ClusteringRequest q = session.Request;

        var sb = new StringBuilder();
        sb.AppendLine($"Dataset         : {q.Dataset.Name}");
        sb.AppendLine($"Total points    : {r.PointCount}");
        if (session.Selection.SkippedRowCount > 0)
            sb.AppendLine($"Skipped rows    : {session.Selection.SkippedRowCount} (missing X / Y)");
        AppendSampling(sb, session.Selection);
        sb.AppendLine($"X / Y           : {session.Selection.XColumn.Name} / {session.Selection.YColumn.Name}");
        sb.AppendLine($"Distance metric : {PlotRenderer.Describe(q.Metric)}");
        sb.AppendLine($"Scaling         : {(q.Normalize ? "Min-Max [0, 1]" : "None")}");
        sb.AppendLine($"Clusters (k)    : {r.K}");
        sb.AppendLine();

        sb.AppendLine($"Algorithm time  : {r.TotalTime.TotalMilliseconds:F3} ms");
        sb.AppendLine($"  Graph build   : {r.GraphBuildTime.TotalMilliseconds:F3} ms");
        sb.AppendLine($"  Sorting       : {r.SortTime.TotalMilliseconds:F3} ms");
        sb.AppendLine($"  Kruskal + DSU : {r.KruskalTime.TotalMilliseconds:F3} ms");
        sb.AppendLine("  (excludes file loading and drawing)");
        sb.AppendLine();

        sb.AppendLine($"Total edges     : {r.TotalEdgeCount}");
        sb.AppendLine($"Selected edges  : {r.SelectedEdges.Count} (n − k)");
        if (r.Spacing is double spacing)
            sb.AppendLine($"Min. inter-cluster distance: {spacing:G6}");
        sb.AppendLine();

        sb.AppendLine("Cluster sizes:");
        for (int c = 0; c < r.K; c++)
            sb.AppendLine($"  Cluster {c + 1,-4}: {r.ClusterSizes[c],6} points");

        _text.Text = sb.ToString();
    }

    /// <summary>Writes the subset selection method, word-wrapped manually to keep the indentation.</summary>
    private static void AppendSampling(StringBuilder sb, PointSelection selection)
    {
        if (!selection.IsSubset)
        {
            sb.AppendLine("Subset          : None (all points)");
            return;
        }

        sb.AppendLine($"Subset          : {selection.Points.Count} / {selection.AvailablePointCount} points");
        sb.AppendLine("Selection method:");
        foreach (string line in Wrap(selection.SamplingDescription, 40))
            sb.AppendLine("  " + line);
    }

    private static IEnumerable<string> Wrap(string text, int width)
    {
        var line = new StringBuilder();
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > width)
            {
                yield return line.ToString();
                line.Clear();
            }
            if (line.Length > 0) line.Append(' ');
            line.Append(word);
        }
        if (line.Length > 0) yield return line.ToString();
    }
}
