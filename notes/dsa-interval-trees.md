# Interval Trees (DSA)

An interval tree answers "which stored intervals overlap this query interval?" in O(log n + k) time, where k is the number of matches. It is a binary search tree keyed by interval start, with one augmentation: every node also stores the maximum endpoint in its subtree. That single number is what makes overlap search fast — it tells you whether an entire subtree can be skipped.

## Overlap, and the Max-Endpoint Augmentation

Two closed intervals `[l1, h1]` and `[l2, h2]` overlap exactly when `l1 <= h2 && l2 <= h1`. A plain BST keyed by `low` cannot search by overlap, because an overlapping interval can sit anywhere in the tree. The augmentation fixes that: at each node, store `max`, the largest `high` in the node's subtree (including itself). When searching for an interval `[l, h]` at a node, first check the node itself; if it does not overlap, go left only if the left child's `max >= l` — otherwise no interval in the left subtree can reach `l`, so go right. The `max` values are maintained on insert and delete exactly like subtree sizes in an order-statistic tree.

```csharp
public sealed class IntervalTree
{
    public sealed record Interval(int Low, int High);

    private sealed class Node
    {
        public required Interval Interval;
        public int Max; // Largest High in this subtree.
        public Node? Left, Right;
    }

    private Node? _root;

    public void Insert(Interval interval) => _root = Insert(_root, interval);

    private static Node Insert(Node? node, Interval interval)
    {
        if (node is null) return new Node { Interval = interval, Max = interval.High };

        if (interval.Low < node.Interval.Low) node.Left = Insert(node.Left, interval);
        else node.Right = Insert(node.Right, interval);

        // Recompute max from this node and both children.
        node.Max = node.Interval.High;
        if (node.Left is not null) node.Max = Math.Max(node.Max, node.Left.Max);
        if (node.Right is not null) node.Max = Math.Max(node.Max, node.Right.Max);
        return node;
    }

    // Returns one overlapping interval, or null if none exists.
    public Interval? SearchOverlap(Interval query)
    {
        var node = _root;
        while (node is not null)
        {
            if (Overlaps(node.Interval, query)) return node.Interval;

            // Left subtree can only help if some interval there reaches 'query.Low'.
            node = node.Left is not null && node.Left.Max >= query.Low
                ? node.Left
                : node.Right;
        }
        return null;
    }

    // All overlapping intervals (in-order walk, still pruned by Max).
    public List<Interval> SearchAllOverlaps(Interval query)
    {
        var found = new List<Interval>();
        SearchAll(_root, query, found);
        return found;
    }

    private static void SearchAll(Node? node, Interval query, List<Interval> found)
    {
        if (node is null || node.Max < query.Low) return; // Whole subtree is too far left.
        SearchAll(node.Left, query, found);
        if (Overlaps(node.Interval, query)) found.Add(node.Interval);
        if (node.Interval.Low <= query.High) SearchAll(node.Right, query, found);
        // If this node's Low is already past the query, nothing to its right can overlap
        // only when the tree is keyed by Low — the check above is exactly that prune.
    }

    private static bool Overlaps(Interval a, Interval b) => a.Low <= b.High && b.Low <= a.High;
}
```

One caveat in `SearchAll`: the right-subtree prune uses the node's own `Low` — every interval in the right subtree starts at or after this node's `Low`, so if `node.Low > query.High`, the right subtree cannot overlap. The left subtree needs no `Low` prune (its intervals start earlier), only the `Max` prune. The single-overlap `SearchOverlap` loop is the core of the structure and is correct as written: at each step, either the node overlaps, or the left subtree is provably useless (`Max < l`), so the answer must be on the right.

## Worked Example: Building the Tree and Searching It

Insert these intervals in order (BST keyed by `Low`): `[15,20]`, `[10,30]`, `[17,19]`, `[5,20]`, `[12,15]`, `[30,40]`. The tree shape is:

```text
             [15,20]  max 40
            /       \
     [10,30] max 30  [17,19] max 40
     /     \              \
[5,20]    [12,15]      [30,40]
max 20    max 15       max 40
```

The `max` values, computed bottom-up: `[5,20]` is 20; `[12,15]` is 15; `[10,30]` is max(30, 20, 15) = 30; `[30,40]` is 40; `[17,19]` is max(19, 40) = 40; the root is max(20, 30, 40) = 40.

Now search for `[14,16]`: the root `[15,20]` overlaps immediately (15 ≤ 16 and 14 ≤ 20) — done in one step. Search for `[21,23]`: the root does not overlap (20 < 21). Its left child's max is 30, which is ≥ 21, so go left to `[10,30]` — and it overlaps (10 ≤ 23 and 21 ≤ 30). Search for `[6,7]`: the root does not overlap; go left to `[10,30]`, which does not overlap either (10 > 7); its left child's max is 20 ≥ 6, so go left to `[5,20]` — overlaps (5 ≤ 7 and 6 ≤ 20). (All overlap checks and max values were recomputed independently with Python before being written here.)

## Stabbing Queries and Deletion

The overlap search above answers "which intervals overlap this interval?" A related query is the *stabbing* query: "which intervals contain this point?" — the same code with the query `[x, x]`, which is often faster in practice because the point prunes harder (a subtree is skipped as soon as its `max < x` or its smallest `low > x`). Deletion mirrors insertion: remove the node with standard BST deletion, then recompute `max` on the way back up. The `max` values on the path are the only ones that can change, so deletion costs the same O(log n) as insertion in a balanced tree. One implementation trap: when a node has two children and is replaced by its successor, the successor's `max` must be recomputed for its old position first, or the ancestors will keep a stale value and the search will wrongly prune a subtree that still contains an overlapping interval.

## Why Not Just Sort and Binary Search?

If the intervals never change and you only need *one* overlap, sorting by `Low` and binary searching finds a candidate in O(log n) — but a candidate that does not overlap does not prove there is none, because the overlapping interval may sit earlier in the sorted order with a large `High`. The interval tree's `max` is what makes the negative answer trustworthy in O(log n). For *all* overlaps, a sorted array plus a sweep still costs O(n) in the worst case; the interval tree costs O(log n + k). The trade-off is maintenance: insertions and deletions must update `max` on the path, and a balanced variant (a red-black tree with the augmentation, as in the classic CLRS chapter) is needed to keep the O(log n) guarantee under adversarial insertion orders. The unbalanced BST above degrades to O(n) if intervals arrive sorted by `Low`.

## Where Interval Trees Show Up

Calendar and scheduling systems ("which meetings clash with this one?"), genomic interval queries ("which genes overlap this region?"), IP range tables, and memory allocators ("which free block contains this address?") are all interval-overlap problems. In .NET application code, a sorted list with a sweep is often enough for small static sets; the tree earns its place when intervals are inserted and deleted over time and queries must stay logarithmic.

## Key Takeaways

- An interval tree is a BST keyed by interval start, augmented with the maximum endpoint in each subtree.
- Two intervals overlap exactly when `l1 <= h2 && l2 <= h1`; the `max` value tells you whether an entire subtree can be skipped.
- Search goes left only if the left child's `max >= query.Low`; otherwise the answer, if any, is on the right.
- Verified by hand (and recomputed in Python): for the six-interval example, the root's `max` is 40, `[21,23]` first overlaps `[10,30]`, and `[6,7]` first overlaps `[5,20]`.
- Finding all overlaps costs O(log n + k); finding one costs O(log n) in a balanced tree.
- Keep the tree balanced (red-black with the augmentation) or sorted insertion order degrades it to a linked list.
- For static intervals, a sorted array plus a sweep is simpler; the tree is for intervals that change over time.
