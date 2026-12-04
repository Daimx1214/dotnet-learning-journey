# Euler Tour Flattening

## The Problem

Many tree queries are about subtrees: sum the values in a subtree, count nodes with a property, or update a whole subtree. Trees are awkward for range data structures, but a depth-first traversal flattens a tree into an array where every subtree becomes one contiguous range. Then a Fenwick tree or segment tree answers subtree queries in `O(log n)`.

Do a DFS from the root and record `tin[u]`, the time node `u` is first visited, using a counter that increments per node. If the subtree of `u` has `size[u]` nodes, the subtree occupies exactly the range `[tin[u], tin[u] + size[u] - 1]` in DFS order. Values are stored in an array indexed by `tin`, and a subtree sum is a range sum over that interval.

## Worked Example

Tree with 7 nodes, edges: 1-2, 2-3, 3-4, 2-5, 5-6, 5-7. Root at 1, DFS visits children in increasing node order. Node values equal their node numbers (value of node `i` is `i`).

DFS order and entry times:

| Node | tin | Subtree range | Subtree nodes | Subtree sum |
|------|-----|---------------|---------------|-------------|
| 1 | 0 | [0, 6] | 1, 2, 3, 4, 5, 6, 7 | 1+2+3+4+5+6+7 = 28 |
| 2 | 1 | [1, 6] | 2, 3, 4, 5, 6, 7 | 2+3+4+5+6+7 = 27 |
| 3 | 2 | [2, 3] | 3, 4 | 3+4 = 7 |
| 4 | 3 | [3, 3] | 4 | 4 |
| 5 | 4 | [4, 6] | 5, 6, 7 | 5+6+7 = 18 |
| 6 | 5 | [5, 5] | 6 | 6 |
| 7 | 6 | [6, 6] | 7 | 7 |

The flattened value array (indexed by `tin`) is `[1, 2, 3, 4, 5, 6, 7]`. A subtree sum is a range sum: subtree of 5 is range `[4, 6]` = 5 + 6 + 7 = 18; subtree of 3 is range `[2, 3]` = 3 + 4 = 7. A point update (change node 6's value from 6 to 10) is a single Fenwick point update, and every subtree sum containing node 6 increases by 4: subtree of 5 becomes 22, subtree of 2 becomes 31, whole tree becomes 32.

The key property to verify: node 3's subtree is `[2, 3]` because its DFS interval contains exactly nodes 3 and 4, and no other node's interval overlaps it partially — intervals are either nested or disjoint, never partially overlapping.

## Implementation

```csharp
// Flatten a rooted tree with an iterative DFS, then answer subtree sums.
sealed class EulerTour
{
    private readonly List<int>[] _adj;
    public int[] Tin { get; }
    public int[] Tout { get; }   // inclusive end of subtree range
    public int[] Flat { get; }   // Flat[tin[u]] = value of u

    public EulerTour(List<int>[] adj, int[] values, int root = 0)
    {
        _adj = adj;
        int n = adj.Length;
        Tin = new int[n];
        Tout = new int[n];
        Flat = new int[n];
        int timer = 0;
        Dfs(root, -1, values, ref timer);
    }

    private void Dfs(int u, int parent, int[] values, ref int timer)
    {
        Tin[u] = timer;
        Flat[timer] = values[u];
        timer++;
        foreach (int v in _adj[u])
            if (v != parent)
                Dfs(v, u, values, ref timer);
        Tout[u] = timer - 1;
    }
}

// Fenwick tree over the flattened array: point update, range sum.
sealed class Fenwick
{
    private readonly long[] _bit;
    public Fenwick(int n) => _bit = new long[n + 1];

    public void Add(int i, long delta) // 0-based index
    {
        for (i++; i < _bit.Length; i += i & -i) _bit[i] += delta;
    }

    public long PrefixSum(int i) // sum of [0, i]
    {
        long s = 0;
        for (i++; i > 0; i -= i & -i) s += _bit[i];
        return s;
    }

    public long RangeSum(int l, int r) => PrefixSum(r) - (l == 0 ? 0 : PrefixSum(l - 1));
}
```

Usage: `SubtreeSum(u) = fenwick.RangeSum(tin[u], tout[u])`.

## Complexity

| Aspect | Bound |
|--------|-------|
| Flattening (one DFS) | `O(n)` |
| Subtree sum / point update | `O(log n)` with a Fenwick tree |
| Subtree range update + point query | `O(log n)` with a Fenwick tree or segment tree with lazy propagation |

## When to Use It

- Subtree sum, count, min/max, or update queries on a static tree (structure never changes, values do).
- Offline queries: sort queries by `tin` and sweep, or answer with a merge-sort tree for k-th smallest in a subtree.
- The same flattening underlies Heavy-Light Decomposition: HLD is Euler tour plus a decomposition that also makes path queries contiguous.

## Key Takeaways

- A DFS assigns each node an entry time `tin[u]`; the subtree of `u` is exactly the contiguous range `[tin[u], tin[u] + size[u] - 1]`.
- In the worked example the flattened array is `[1, 2, 3, 4, 5, 6, 7]`; subtree of 5 is range `[4, 6]` summing to 18, subtree of 3 is range `[2, 3]` summing to 7.
- Subtree intervals are always nested or disjoint, never partially overlapping, which is what makes range data structures applicable.
- A Fenwick tree over the flattened array gives `O(log n)` subtree sums and point updates; a segment tree adds range updates.
- This only handles subtree queries; path queries need Heavy-Light Decomposition on top.
