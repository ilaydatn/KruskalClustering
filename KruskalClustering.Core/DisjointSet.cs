namespace KruskalClustering.Core;

/// <summary>
/// Disjoint Set (Union-Find), written from scratch. Kruskal uses it to check in near-constant
/// time whether an edge's endpoints are already connected (adding the edge would form a cycle).
///
/// Path compression + union by rank give O(α(n)) amortised cost per operation. Memory: O(n).
/// </summary>
public sealed class DisjointSet
{
    /// <summary>parent[i] = parent of i; i is a root (set representative) when parent[i] == i.</summary>
    private readonly int[] _parent;

    /// <summary>
    /// Upper bound on the height of the tree rooted at i (meaningful only for roots).
    /// Path compression does not update it, so it is a bound rather than the exact height.
    /// </summary>
    private readonly int[] _rank;

    /// <summary>Number of elements in the set rooted at i (meaningful only for roots).</summary>
    private readonly int[] _size;

    public int ElementCount => _parent.Length;

    /// <summary>Current number of disjoint sets. Starts at n; each successful Union decrements it.</summary>
    public int SetCount { get; private set; }

    /// <summary>MakeSet: every element starts as its own singleton set. O(n).</summary>
    public DisjointSet(int elementCount)
    {
        if (elementCount < 0)
            throw new ArgumentOutOfRangeException(nameof(elementCount), "Element count cannot be negative.");

        _parent = new int[elementCount];
        _rank = new int[elementCount];
        _size = new int[elementCount];

        for (int i = 0; i < elementCount; i++)
        {
            _parent[i] = i;
            _rank[i] = 0;
            _size[i] = 1;
        }

        SetCount = elementCount;
    }

    /// <summary>
    /// Returns the root of x's set. Iterative two-pass path compression: find the root, then
    /// point every node on the path directly at it. Iterative to avoid deep recursion.
    /// </summary>
    public int Find(int x)
    {
        ValidateIndex(x);

        int root = x;
        while (_parent[root] != root)
        {
            root = _parent[root];
        }

        // Path compression.
        while (_parent[x] != root)
        {
            int next = _parent[x];
            _parent[x] = root;
            x = next;
        }

        return root;
    }

    /// <summary>
    /// Merges the sets containing a and b. Returns true if they were separate (edge accepted),
    /// false if already connected (edge would form a cycle and is rejected).
    /// </summary>
    public bool Union(int a, int b)
    {
        int rootA = Find(a);
        int rootB = Find(b);

        if (rootA == rootB)
            return false;

        // Union by rank: attach the shorter tree under the taller one.
        if (_rank[rootA] < _rank[rootB])
        {
            (rootA, rootB) = (rootB, rootA);
        }

        _parent[rootB] = rootA;
        _size[rootA] += _size[rootB];

        // Height grows only when two trees of equal rank are merged.
        if (_rank[rootA] == _rank[rootB])
        {
            _rank[rootA]++;
        }

        SetCount--;
        return true;
    }

    public bool Connected(int a, int b) => Find(a) == Find(b);

    public int SizeOf(int x) => _size[Find(x)];

    private void ValidateIndex(int x)
    {
        if ((uint)x >= (uint)_parent.Length)
            throw new ArgumentOutOfRangeException(nameof(x), $"Invalid element index: {x}. Valid range: 0..{_parent.Length - 1}.");
    }
}
