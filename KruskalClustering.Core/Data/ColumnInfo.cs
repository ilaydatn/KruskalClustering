namespace KruskalClustering.Core.Data;

/// <summary>
/// A column's role in clustering. Only <see cref="Feature"/> columns can be chosen as X / Y;
/// all others are ignored by the algorithm.
/// </summary>
public enum ColumnRole
{
    /// <summary>Numeric feature, selectable as X or Y.</summary>
    Feature,

    /// <summary>Ground-truth class / cluster label (e.g. "class", "species", 3rd column of benchmark files).</summary>
    Label,

    /// <summary>Non-numeric column (e.g. "Iris-setosa", "Kecimen", "Male").</summary>
    Text,

    /// <summary>Identifier / row-number column (e.g. "CustomerID"); numeric but meaningless as a distance.</summary>
    Identifier,

    /// <summary>Column with no valid values.</summary>
    Empty
}

/// <summary>Column metadata produced by the parser.</summary>
public sealed class ColumnInfo
{
    /// <summary>Zero-based position in the file.</summary>
    public int Index { get; }

    /// <summary>Header name, or "Column 1", "Column 2", ... when the file has no header.</summary>
    public string Name { get; }

    /// <summary>True if every non-missing value parsed as a number.</summary>
    public bool IsNumeric { get; }

    /// <summary>Number of valid numeric values (missing / malformed cells excluded).</summary>
    public int NumericValueCount { get; }

    /// <summary>Assigned automatically; can be changed with <see cref="Dataset.OverrideRole"/>.</summary>
    public ColumnRole Role { get; internal set; }

    /// <summary>Short explanation of why the role was assigned.</summary>
    public string Reason { get; internal set; }

    public bool IsSelectable => Role == ColumnRole.Feature;

    internal ColumnInfo(int index, string name, bool isNumeric, int numericValueCount, ColumnRole role, string reason)
    {
        Index = index;
        Name = name;
        IsNumeric = isNumeric;
        NumericValueCount = numericValueCount;
        Role = role;
        Reason = reason;
    }

    public override string ToString() => $"{Name} [{Role}]";
}
