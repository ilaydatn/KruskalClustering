namespace KruskalClustering.Core.Data;

/// <summary>
/// <see cref="DataParser"/> settings. Any null setting is detected from the file content, so the
/// same parser handles both UEF benchmark TXT files and UCI / Kaggle CSV files.
/// </summary>
public sealed class ParserOptions
{
    /// <summary>Delimiter; null → auto-detect (',', ';', '\t', falling back to whitespace).</summary>
    public char? Delimiter { get; init; }

    /// <summary>Whether the first row is a header; null → auto-detect.</summary>
    public bool? HasHeader { get; init; }

    /// <summary>Ignore columns whose name indicates a label (class, label, species, ...).</summary>
    public bool IgnoreLabelColumnsByName { get; init; } = true;

    /// <summary>Ignore identifier columns (ID, CustomerID, ...).</summary>
    public bool IgnoreIdentifierColumns { get; init; } = true;

    /// <summary>
    /// In headerless files, treat a last column with few distinct integers as a label
    /// (UEF benchmark files use the "x y label" format without a header).
    /// </summary>
    public bool DetectTrailingIntegerLabel { get; init; } = true;

    /// <summary>Maximum number of lines inspected for auto-detection.</summary>
    public int SampleLineCount { get; init; } = 50;

    /// <summary>Lines starting with any of these characters are skipped as comments.</summary>
    public string CommentPrefixes { get; init; } = "#%";

    public static ParserOptions Default { get; } = new();
}
