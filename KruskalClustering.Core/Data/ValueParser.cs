using System.Globalization;

namespace KruskalClustering.Core.Data;

/// <summary>
/// Parses a single cell, which is a number, missing (empty / "NA" / "?") or text.
/// Missing and text are kept distinct so a few blank cells don't turn a column into text.
/// </summary>
internal static class ValueParser
{
    private static readonly HashSet<string> MissingTokens =
        new(StringComparer.OrdinalIgnoreCase) { "", "?", "na", "n/a", "nan", "null", "none", "-" };

    public static bool IsMissing(string raw) => MissingTokens.Contains(raw.Trim());

    /// <summary>
    /// Tries the invariant format ("3.14") first. If the delimiter is not a comma and the text has
    /// a comma but no dot, retries with the comma as decimal separator ("3,14").
    /// </summary>
    public static bool TryParse(string raw, char? delimiter, out double value)
    {
        string s = raw.Trim();

        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            return double.IsFinite(value);

        if (delimiter != ',' && s.Contains(',') && !s.Contains('.'))
        {
            string swapped = s.Replace(',', '.');
            if (double.TryParse(swapped, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return double.IsFinite(value);
        }

        value = double.NaN;
        return false;
    }
}
