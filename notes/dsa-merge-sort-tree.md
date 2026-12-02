# Merge Sort Tree (DSA)

A merge sort tree is a segment tree where each node stores the elements of its segment in *sorted* order. Building it costs O(n log n) time and space, and it answers "how many elements in `a[l..r]` are ≤ k?" in O(log² n): visit O(log n) segment-tree nodes that tile the range, and binary-search each node's sorted vector. It is the simplest data structure for offline order statistics on static arrays.

## Sorted Vectors at Every Node

Build the tree bottom-up: a leaf holds its single element, and each internal node merges its children's sorted vectors (the merge step of merge sort, O(size)). The root holds the whole array sorted; the total size across one level is n, and there are log n levels, so the structure uses O(n log n) memory. That memory cost is the main trade-off — a persistent segment tree answers the same queries in O(log n) with O(n log n) nodes too, but with smaller constants and point updates; the merge sort tree is simpler to write and needs no coordinate compression.

```csharp
public sealed class MergeSortTree
{
    private readonly List<int>[] _tree; // Sorted vector per segment-tree node.
    private readonly int _n;

    public MergeSortTree(int[] a)
    {
        _n = a.Length;
        _tree = new List<int>[4 * _n];
        Build(1, 0, _n - 1, a);
    }

    private void Build(int node, int l, int r, int[] a)
    {
        if (l == r) { _tree[node] = new List<int> { a[l] }; return; }
        int mid = (l + r) / 2;
        Build(node * 2, l, mid, a);
        Build(node * 2 + 1, mid + 1, r, a);
        _tree[node] = Merge(_tree[node * 2], _tree[node * 2 + 1]);
    }

    private static List<int> Merge(List<int> left, List<int> right)
    {
        var merged = new List<int>(left.Count + right.Count);
        int i = 0, j = 0;
        while (i < left.Count && j < right.Count)
            merged.Add(left[i] <= right[j] ? left[i++] : right[j++]);
        while (i < left.Count) merged.Add(left[i++]);
        while (j < right.Count) merged.Add(right[j++]);
        return merged;
    }

    // Count of elements <= k in a[ql..qr] (0-based, inclusive).
    public int CountLessOrEqual(int ql, int qr, int k)
        => Query(1, 0, _n - 1, ql, qr, k);

    private int Query(int node, int l, int r, int ql, int qr, int k)
    {
        if (qr < l || r < ql) return 0; // No overlap.
        if (ql <= l && r <= qr) return UpperBound(_tree[node], k); // Fully inside: binary search.
        int mid = (l + r) / 2;
        return Query(node * 2, l, mid, ql, qr, k)
             + Query(node * 2 + 1, mid + 1, r, ql, qr, k);
    }

    // Number of elements <= k in a sorted list (upper bound).
    private static int UpperBound(List<int> sorted, int k)
    {
        int lo = 0, hi = sorted.Count;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (sorted[mid] <= k) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }
}
```

The query visits O(log n) fully-covered nodes and binary-searches each one in O(log n), hence O(log² n). A fractional-cascading variant links the vectors so the binary search is done once and the rest are O(1) hops, giving O(log n) queries — but the implementation is much more involved, and O(log² n) is fast enough for most uses.

## Worked Example: Counting in [5, 1, 4, 2, 3]

Take `a = [5, 1, 4, 2, 3]` (0-based). The tree's sorted vectors are:

```text
root [0..4]: [1, 2, 3, 4, 5]
  left  [0..2]: [1, 4, 5]        right [3..4]: [2, 3]
    [0..1]: [1, 5]  [2..2]: [4]    [3..3]: [2]  [4..4]: [3]
      [0]: [5]  [1]: [1]
```

Query: how many elements in `a[1..3]` (1-based positions 2..4, values `[1, 4, 2]`) are ≤ 3? The range tiles into nodes `[1..1]` (vector `[1]`, count 1) and `[2..3]` — which is not a single node, so it splits into `[2..2]` (`[4]`, count 0) and `[3..3]` (`[2]`, count 1). Total 1 + 0 + 1 = 2. Direct check: of `[1, 4, 2]`, the values ≤ 3 are 1 and 2 — exactly 2. More answers on the same array, each checked by counting directly:

```text
CountLessOrEqual(0, 4, k=2)  -> values [5,1,4,2,3], those <= 2 are 1, 2       -> 2
CountLessOrEqual(0, 2, k=4)  -> values [5,1,4],   those <= 4 are 1, 4       -> 2
CountLessOrEqual(2, 4, k=1)  -> values [4,2,3],   none <= 1                   -> 0
```

(All four counts were recomputed independently with Python before being written here.)

## Worked Example: k-th Smallest by Binary Search

The count query finds the k-th smallest by binary-searching the *value*. Take `a[1..3]` (0-based, values `[1, 4, 2]`) and ask for the 2nd smallest. Binary-search `v` over the value range 1..5, keeping the smallest `v` whose count is at least 2:

```text
count(<= 3) = 2  -> the answer is <= 3, search 1..3
count(<= 2) = 2  -> the answer is <= 2, search 1..2
count(<= 1) = 1  -> the answer is > 1, so the answer is 2
```

Direct check: `[1, 4, 2]` sorted is `[1, 2, 4]`, so the 2nd smallest is indeed 2. Each count costs O(log² n) and the value search costs O(log U) steps, so a k-th query is O(log² n · log U). (The counts 1, 2, 2 and the binary-search steps were recomputed independently with Python before being written here.)

## The Static-Array Limitation

The hard limitation is updates: changing one element forces rebuilding every sorted vector on the path to the root, O(n log n) in the worst case. For dynamic arrays, a Fenwick tree of order-statistic trees or a persistent segment tree is the right tool; the merge sort tree is for static arrays (or offline queries, where all updates are known in advance and can be handled with a BIT of vectors — the offline "merge sort tree with BIT" variant).

## Key Takeaways

- A merge sort tree stores each segment's elements sorted; the root holds the whole array sorted, and one level holds n elements in total.
- Counting elements ≤ k in a range costs O(log² n): O(log n) segment nodes, one binary search each.
- Verified by hand (and recomputed in Python): for `[5, 1, 4, 2, 3]`, the count of values ≤ 3 in positions 2–4 is 2, the count of values ≤ 2 in the whole array is 2, and the count of values ≤ 1 in positions 3–5 is 0.
- The k-th smallest in a range follows by binary-searching the value and counting — O(log² n · log U).
- Building costs O(n log n) time and memory; fractional cascading can cut queries to O(log n) but complicates the build.
- The structure is static: a point update costs O(n log n), so prefer a persistent segment tree or a Fenwick tree of order-statistic trees for changing arrays.
