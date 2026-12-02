using System.Text.RegularExpressions;

namespace KruskalClustering.Core.Data;

/// <summary>
/// Assigns a role to each column so that ground-truth labels and non-numeric columns never
/// reach the clustering input. Rules, first match wins:
///   1. No values                    → Empty
///   2. Not numeric                  → Text        (e.g. Iris "species", Raisin "Class")
///   3. Name indicates a label       → Label       (e.g. "class", "label", "Category")
///   4. Name indicates an identifier → Identifier  (e.g. "CustomerID")
///   5. Headerless file whose last column holds few distinct integers → Label (UEF benchmark format)
///   6. Otherwise                    → Feature
/// </summary>
internal static class ColumnClassifier
{
    /// <summary>Label/target column names, compared after lower-casing and stripping non-alphanumerics.</summary>
    private static readonly HashSet<string> LabelNames = new(StringComparer.Ordinal)
    {
        "label", "labels", "class", "classes", "classlabel", "target", "species",
        "cluster", "clusterid", "category", "type", "variety", "outcome",
        "groundtruth", "truth", "ytrue", "diagnosis", "sinif", "etiket"
    };

    /// <summary>Separated identifier names such as "id", "row_id", "customer id" (case-insensitive).</summary>
    private static readonly Regex SeparatedIdPattern =
        new(@"(^|[\s_\-.])id$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// CamelCase identifier names such as "CustomerID". Case-sensitive so that ordinary names
    /// like "Paid" (Facebook Metrics) are not matched.
    /// </summary>
    private static readonly Regex CamelCaseIdPattern = new(@"[a-z](ID|Id)$", RegexOptions.CultureInvariant);

    private static readonly HashSet<string> IdentifierNames = new(StringComparer.Ordinal)
    {
        "id", "index", "no", "rowid", "rownumber", "sira", "sirano"
    };

    internal readonly record struct ColumnStats(
        int Index, string Name, int NonMissingCount, int NumericCount,
        bool AllIntegers, int DistinctCount);

    public static ColumnInfo[] Classify(
        IReadOnlyList<ColumnStats> stats, bool hasHeader, int rowCount, ParserOptions options)
    {
        var result = new ColumnInfo[stats.Count];

        for (int i = 0; i < stats.Count; i++)
        {
            ColumnStats s = stats[i];

            // A column is numeric only if every non-missing cell parses as a number.
            bool isNumeric = s.NumericCount > 0 && s.NumericCount == s.NonMissingCount;
            (ColumnRole role, string reason) = Decide(s, isNumeric, hasHeader, options);

            result[i] = new ColumnInfo(s.Index, s.Name, isNumeric, s.NumericCount, role, reason);
        }

        if (!hasHeader && options.DetectTrailingIntegerLabel)
            ApplyTrailingLabelRule(result, stats, rowCount);

        return result;
    }

    private static (ColumnRole, string) Decide(ColumnStats s, bool isNumeric, bool hasHeader, ParserOptions options)
    {
        if (s.NonMissingCount == 0)
            return (ColumnRole.Empty, "Column has no valid values.");

        if (!isNumeric)
            return (ColumnRole.Text, "Contains non-numeric values.");

        // Name-based rules only apply to real headers, not generated "Column N" names.
        if (hasHeader)
        {
            string normalized = Normalize(s.Name);

            if (options.IgnoreLabelColumnsByName && LabelNames.Contains(normalized))
                return (ColumnRole.Label, "Column name indicates a ground-truth label / class column.");

            if (options.IgnoreIdentifierColumns &&
                (IdentifierNames.Contains(normalized) ||
                 SeparatedIdPattern.IsMatch(s.Name.Trim()) ||
                 CamelCaseIdPattern.IsMatch(s.Name.Trim())))
                return (ColumnRole.Identifier, "Column name indicates an identifier / row number column.");
        }

        return (ColumnRole.Feature, "Numeric feature.");
    }

    /// <summary>
    /// Headerless files (UEF benchmarks, UCI Seeds / Banknote) keep the label in the LAST column.
    /// It is treated as a label when all values are integers, the distinct count is small
    /// (≤ max(2, min(50, rows/10))), and at least 2 numeric features remain afterwards.
    /// Can be undone via <see cref="Dataset.OverrideRole"/>.
    /// </summary>
    private static void ApplyTrailingLabelRule(ColumnInfo[] columns, IReadOnlyList<ColumnStats> stats, int rowCount)
    {
        if (columns.Length == 0) return;

        int last = columns.Length - 1;
        if (columns[last].Role != ColumnRole.Feature) return;

        int featureCount = columns.Count(c => c.Role == ColumnRole.Feature);
        if (featureCount < 3) return;

        ColumnStats s = stats[last];
        int maxDistinct = Math.Max(2, Math.Min(50, rowCount / 10));

        if (s.AllIntegers && s.DistinctCount <= maxDistinct)
        {
            columns[last].Role = ColumnRole.Label;
            columns[last].Reason =
                $"Last column of a headerless file contains only {s.DistinctCount} distinct integers; treated as a ground-truth label.";
        }
    }

    /// <summary>"Class Label" → "classlabel", "Sınıf" → "sinif" (Turkish characters folded to ASCII).</summary>
    private static string Normalize(string name)
    {
        Span<char> buffer = stackalloc char[name.Length];
        int len = 0;

        foreach (char raw in name)
        {
            char c = char.ToLowerInvariant(raw) switch
            {
                'ı' => 'i', 'ş' => 's', 'ğ' => 'g', 'ü' => 'u', 'ö' => 'o', 'ç' => 'c',
                var other => other
            };
            if (char.IsAsciiLetterOrDigit(c)) buffer[len++] = c;
        }

        return new string(buffer[..len]);
    }
}
