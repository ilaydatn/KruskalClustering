# Kruskal-Based Graph Clustering

Algorithm Analysis and Design — Individual Assignment 2
"Graph-Based Clustering with Greedy Algorithms"

This is a desktop (WinForms) application. It treats two-dimensional points as the nodes of a graph and the distances between them as edge weights. It then splits the data into `k` clusters by **stopping Kruskal's algorithm after n − k merges**.

Kruskal's algorithm, the Disjoint Set (Union-Find), the graph structure and the distance metrics are **written from scratch in this project's own source code**.
The project uses no ready-made MST, Prim, Kruskal or clustering library. ScottPlot is used only to draw the charts.

---

## Requirements

| Component | Version |
|---|---|
| Operating system | Windows 10 / 11 (required by WinForms) |
| .NET SDK | **.NET 10** (developed with 10.0.202) |
| Charting library | **ScottPlot.WinForms 5.1.59** (NuGet; restored automatically on build) |
| IDE (optional) | Visual Studio 2022 17.14+ / Visual Studio 2026, JetBrains Rider, or VS Code + C# Dev Kit |

Check the installed .NET SDK:

```powershell
dotnet --version
```

If the output is not `10.x.x`, download the SDK from <https://dotnet.microsoft.com/download/dotnet/10.0>.

---

## Building and Running

### Command line

1. Go to the project root (the folder containing this `README.md`):

   ```powershell
   cd "C:\...\algorithm"
   ```

2. Restore NuGet packages (ScottPlot is downloaded on first restore; requires an internet connection):

   ```powershell
   dotnet restore KruskalClustering.slnx
   ```

3. Build the solution:

   ```powershell
   dotnet build KruskalClustering.slnx -c Release
   ```

4. Run the application:

   ```powershell
   dotnet run --project KruskalClustering.App -c Release
   ```

> Use the **Release** configuration for timing measurements. Debug builds are noticeably slower.

### Visual Studio

1. Open `KruskalClustering.slnx`.
2. In Solution Explorer, right-click `KruskalClustering.App` and choose **Set as Startup Project**.
3. Select the **Release** configuration and run with **F5** (or Ctrl+F5).

---

## Usage

1. Click **Open File (CSV / TXT)...** to load a data file. The **Data Table** tab shows the data as a table.
2. Choose two numeric features in **X axis** and **Y axis**. These lists contain only the numeric columns that can be used for clustering.
3. Optionally choose a **Point limit** (All, 100, 250, 500, 1000) to cluster a fixed random subset (see [Subset Sampling](#subset-sampling)).
4. Set **Clusters (k)** (1 ≤ k ≤ n).
5. Choose a **Distance metric**: Euclidean, Manhattan or Chebyshev.
6. If the two features have very different ranges (common in Group B datasets), tick **Apply Min-Max scaling**.
7. Click **Run Clustering**.

| Tab | Content |
|---|---|
| Data Table | Raw data. After clustering, a **Cluster** column appears on the far right |
| 1. Original Data | All points in a single colour |
| 2. Clustering Result | Each cluster in its own colour, with cluster sizes in the legend |
| 3. Graph View | The n − k edges selected by Kruskal. The **Show edges selected by Kruskal** checkbox shows or hides them |

The **Information** panel (bottom left) shows:
- the total number of points and k
- the number of points in each cluster
- the selected and total edge counts
- the minimum distance between clusters
- the algorithm's running time in ms, split into graph build, sorting and Kruskal + DSU

The running time covers only **graph construction, sorting and the Kruskal step**. File loading and drawing are **excluded**.

In the charts, zoom with the mouse wheel and pan by dragging with the left mouse button.

---

## Supported Data Formats

- Extensions: `.csv`, `.txt`, `.data`, `.tsv`
- The delimiter is detected automatically: tab, `;`, `,` or whitespace (as in the UEF benchmark `.txt` files).
- The header row is detected automatically. Files without a header get the column names `Column 1`, `Column 2`, ...
- Numbers can use a decimal point (`3.14`). Semicolon-delimited files can also use a decimal comma (`3,14`).
- Missing values are written as empty cells, `?`, `NA`, `NaN`, etc. If X or Y is missing in a row, that row is skipped.

**Automatically ignored columns** (the assignment says ground-truth labels must not be used):

| Role | Example |
|---|---|
| `Text` | Iris `Iris-setosa`, Raisin `Class`, Mall Customers `Genre` |
| `Label` | Columns named `class`, `label`, `species`, `category`, `target`, ... |
| `Identifier` | `ID`, `CustomerID`, `Index` |
| Trailing integer column (headerless files) | The 3rd column of the UEF files (Aggregation, Jain, R15, ...) and the class column in Seeds / Banknote |

Ignored columns stay visible in the Data Table, greyed out and marked as ignored in the header. The Information panel also lists them.

---

## Subset Sampling

When you choose a point limit, the subset is drawn by **simple random sampling without replacement with a fixed seed (42)**, using a partial Fisher–Yates shuffle. The selected points keep their original file order. The same file and limit always give the same subset, so results and timings can be reproduced.
Random sampling is used instead of taking the first N rows because many benchmark and UCI files are sorted by class. Taking the first N rows would leave out entire clusters.

---

## Project Structure

```
algorithm/
├── KruskalClustering.slnx
├── README.md
├── datasets/                        # Sample data files
├── results/                         # Experiment tables and figures
├── KruskalClustering.Core/          # Algorithm layer (UI-independent class library)
│   ├── Point2D.cs                   # Graph node
│   ├── Edge.cs                      # Weighted undirected edge
│   ├── Graph.cs                     # Complete graph (edge list)
│   ├── DistanceMetrics.cs           # Euclidean / Manhattan / Chebyshev
│   ├── FeatureScaler.cs             # Min-Max scaling
│   ├── DisjointSet.cs               # Union-Find (path compression + union by rank)
│   ├── KruskalClusterer.cs          # Kruskal clustering, stopped after n − k merges
│   ├── ClusteringResult.cs          # Result and timing measurements
│   └── Data/                        # CSV / TXT parsing, column filtering, subset sampling
│       ├── DataParser.cs
│       ├── LineTokenizer.cs
│       ├── ValueParser.cs
│       ├── ColumnClassifier.cs
│       ├── ColumnInfo.cs
│       ├── Dataset.cs
│       ├── ParserOptions.cs
│       └── SubsetSampler.cs
└── KruskalClustering.App/           # WinForms user interface
    ├── Program.cs
    ├── MainForm.cs
    ├── Controls/                    # ControlPanel, InfoPanel, DataTableView, PlotView, GraphView
    ├── Rendering/                   # PlotRenderer (ScottPlot drawing), ClusterPalette
    └── Services/ClusteringService.cs
```

---

## Library Usage

| Purpose | Implementation | Assignment rule |
|---|---|---|
| MST / Kruskal / Union-Find / clustering | **Own code** (`KruskalClustering.Core`) | Ready-made libraries forbidden |
| Edge sorting | .NET `Array.Sort` | Allowed |
| File reading | .NET `System.IO` | Allowed |
| User interface | Windows Forms | Allowed |
| Chart drawing | ScottPlot 5 | Allowed |
