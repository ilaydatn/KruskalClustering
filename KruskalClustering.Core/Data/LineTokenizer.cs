using System.Text;

namespace KruskalClustering.Core.Data;

/// <summary>Splits lines into cells and detects the delimiter.</summary>
internal static class LineTokenizer
{
    /// <summary>
    /// Candidate delimiters in priority order. Comma is last because files using a decimal
    /// comma ("1,5") with tab / semicolon delimiters may also look consistent on comma.
    /// </summary>
    private static readonly char[] CandidateDelimiters = { '\t', ';', ',' };

    /// <summary>
    /// delimiter == null → split on runs of whitespace (UEF TXT format).
    /// Otherwise → quote-aware CSV split ("a,b" is one cell, "" is an escaped quote).
    /// </summary>
    public static string[] Split(string line, char? delimiter)
    {
        if (delimiter is null)
            return line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        char d = delimiter.Value;
        var cells = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    // "" inside quotes is a literal quote; a single " closes the quoted section.
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == d)
            {
                cells.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        cells.Add(current.ToString().Trim());
        return cells.ToArray();
    }

    /// <summary>
    /// A candidate is consistent if it splits every sample line into the same number (≥ 2) of
    /// cells; the consistent candidate with the most cells wins. Returns null (whitespace) if none.
    /// </summary>
    public static char? DetectDelimiter(IReadOnlyList<string> sampleLines)
    {
        char? best = null;
        int bestCount = 1;

        foreach (char candidate in CandidateDelimiters)
        {
            int expected = -1;
            bool consistent = true;

            foreach (string line in sampleLines)
            {
                int count = Split(line, candidate).Length;
                if (expected == -1) expected = count;
                else if (count != expected) { consistent = false; break; }
            }

            if (consistent && expected > bestCount)
            {
                best = candidate;
                bestCount = expected;
            }
        }

        return best;
    }
}
