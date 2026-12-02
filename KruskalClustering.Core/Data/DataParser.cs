namespace KruskalClustering.Core.Data;

/// <summary>
/// Reads CSV / TXT files into a <see cref="Dataset"/>. Pipeline:
///   1. Drop blank and comment lines.
///   2. Detect the delimiter and split lines into cells (LineTokenizer).
///   3. Detect the header row.
///   4. Parse cells as numbers (ValueParser).
///   5. Assign column roles, ignoring label / text / identifier columns (ColumnClassifier).
/// The format is inferred from content, not the file extension.
/// </summary>
public static class DataParser
{
    /// <summary>Supported file extensions (used for the open-file dialog filter).</summary>
    public static IReadOnlyList<string> SupportedExtensions { get; } = new[] { ".csv", ".txt", ".data", ".tsv" };

    /// <summary>Reads and parses a file. Encoding (UTF-8 / BOM) is detected automatically.</summary>
    public static Dataset ParseFile(string path, ParserOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
            throw new FileNotFoundException("Data file not found.", path);

        string[] lines = File.ReadAllLines(path);
        return ParseLines(lines, Path.GetFileNameWithoutExtension(path), path, options);
    }

    /// <summary>Parses in-memory text (e.g. for tests or pasted data).</summary>
    public static Dataset ParseText(string text, string name = "Data", ParserOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        string[] lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        return ParseLines(lines, name, null, options);
    }

    private static Dataset ParseLines(IEnumerable<string> allLines, string name, string? path, ParserOptions? options)
    {
        options ??= ParserOptions.Default;

        var lines = allLines
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Where(l => options.CommentPrefixes.IndexOf(l.TrimStart()[0]) < 0)
            .ToList();

        if (lines.Count == 0)
            throw new InvalidDataException("The file contains no readable data rows.");

        char? delimiter = options.Delimiter
            ?? LineTokenizer.DetectDelimiter(lines.Take(options.SampleLineCount).ToList());

        var rows = lines.Select(l => LineTokenizer.Split(l, delimiter)).ToList();

        bool hasHeader = options.HasHeader ?? DetectHeader(rows, delimiter);

        // Column count = widest row; missing cells are treated as empty.
        int columnCount = rows.Max(r => r.Length);

        string[] headers = new string[columnCount];
        for (int c = 0; c < columnCount; c++)
        {
            string? h = hasHeader && c < rows[0].Length ? rows[0][c] : null;
            headers[c] = string.IsNullOrWhiteSpace(h) ? $"Column {c + 1}" : h;
        }

        string[][] dataRows = (hasHeader ? rows.Skip(1) : rows).ToArray();
        int rowCount = dataRows.Length;

        if (rowCount == 0)
            throw new InvalidDataException("The file contains no data rows besides the header.");

        var numeric = new double[columnCount][];
        var stats = new ColumnClassifier.ColumnStats[columnCount];

        for (int c = 0; c < columnCount; c++)
        {
            var values = new double[rowCount];
            int nonMissing = 0, numericCount = 0;
            bool allIntegers = true;
            var distinct = new HashSet<double>();

            for (int r = 0; r < rowCount; r++)
            {
                string cell = c < dataRows[r].Length ? dataRows[r][c] : string.Empty;

                if (ValueParser.IsMissing(cell))
                {
                    values[r] = double.NaN;
                    continue;
                }

                nonMissing++;

                if (ValueParser.TryParse(cell, delimiter, out double v))
                {
                    values[r] = v;
                    numericCount++;
                    if (v != Math.Floor(v)) allIntegers = false;

                    // Distinct count only feeds the label heuristic; capped to bound memory.
                    if (distinct.Count <= 1000) distinct.Add(v);
                }
                else
                {
                    values[r] = double.NaN;
                }
            }

            numeric[c] = values;
            stats[c] = new ColumnClassifier.ColumnStats(
                c, headers[c], nonMissing, numericCount, allIntegers && numericCount > 0, distinct.Count);
        }

        ColumnInfo[] columns = ColumnClassifier.Classify(stats, hasHeader, rowCount, options);

        return new Dataset(name, path, delimiter, hasHeader, columns, dataRows, numeric);
    }

    /// <summary>
    /// The first row is a header if none of its cells are numeric, or if any column has text
    /// in row 1 and a number in row 2 (e.g. "Annual Income (k$)" above "15").
    /// </summary>
    private static bool DetectHeader(IReadOnlyList<string[]> rows, char? delimiter)
    {
        string[] first = rows[0];

        bool noneNumeric = first.All(cell => !ValueParser.TryParse(cell, delimiter, out _));
        if (noneNumeric) return true;
        if (rows.Count < 2) return false;

        string[] second = rows[1];
        int n = Math.Min(first.Length, second.Length);

        for (int c = 0; c < n; c++)
        {
            bool firstIsText = !ValueParser.IsMissing(first[c]) && !ValueParser.TryParse(first[c], delimiter, out _);
            bool secondIsNumber = ValueParser.TryParse(second[c], delimiter, out _);
            if (firstIsText && secondIsNumber) return true;
        }

        return false;
    }
}
