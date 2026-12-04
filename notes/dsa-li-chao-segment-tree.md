# Li Chao Segment Tree

## The Problem

You have a dynamic set of lines `y = m * x + b` and two operations: insert a line, and query the minimum (or maximum) value at a point `x`. A naive scan of all lines costs `O(n)` per query. The Li Chao segment tree answers both operations in `O(log C)`, where `C` is the range of `x` values.

The idea: build a segment tree over the `x` domain. Each node stores the single line that is best at the node's midpoint. When inserting a new line, compare it with the stored line at the midpoint, keep the better one there, and recurse into the half where the losing line could still win. A line can only beat the stored line on at most one side of the midpoint (two lines cross at most once), so one recursive descent is enough.

## Worked Example

Domain `x` in `[0, 10]`, minimisation. Insert `y = 2x + 1` first, then `y = -x + 5`.

The two lines cross where `2x + 1 = -x + 5`, i.e. `3x = 4`, so `x = 4/3` (about 1.33). For `x < 4/3`, `2x + 1` is smaller; for `x > 4/3`, `-x + 5` is smaller.

| x | 2x + 1 | -x + 5 | Minimum |
|---|--------|--------|---------|
| 0 | 1      | 5      | 1       |
| 1 | 3      | 4      | 3       |
| 2 | 5      | 3      | 3       |
| 5 | 11     | 0      | 0       |
| 10| 21     | -5     | -5      |

Inserting the second line: at the midpoint `x = 5`, `-x + 5 = 0` beats `2x + 1 = 11`, so `-x + 5` takes the root node. The displaced line `2x + 1` can only win on the left side (below the crossing point `4/3`), so it descends to the left child `[0, 5]`. At that child's midpoint `x = 2`, `2x + 1 = 5` loses to `-x + 5 = 3`, so it descends further left, eventually landing where it wins, near `x = 0`.

A query at `x = 2` walks from the root down, taking the minimum of the stored line at each visited node: root gives `-2 + 5 = 3`, the left child gives `2 * 2 + 1 = 5`, so the answer is `3`. A query at `x = 0` gives `min(5, 1) = 1` once the stored line on the left path is `2x + 1`.

## Implementation

```csharp
// Li Chao tree for minimum queries over x in [XMin, XMax].
sealed class LiChaoTree
{
    private sealed class Line
    {
        public long M, B;
        public Line(long m, long b) { M = m; B = b; }
        public long Eval(long x) => M * x + B;
    }

    private sealed class Node
    {
        public Line Line = new Line(0, long.MaxValue / 4); // y = +inf
        public Node? Left, Right;
    }

    private readonly long _xMin, _xMax;
    private readonly Node _root = new();

    public LiChaoTree(long xMin, long xMax) { _xMin = xMin; _xMax = xMax; }

    public void AddLine(long m, long b) => Insert(_root, _xMin, _xMax, new Line(m, b));

    private static void Insert(Node node, long l, long r, Line nw)
    {
        long mid = l + (r - l) / 2;
        Line low = node.Line, high = nw;
        if (high.Eval(mid) < low.Eval(mid))
            (low, high) = (high, low); // low is better at mid
        node.Line = low;
        if (l == r) return;
        if (high.Eval(l) < low.Eval(l))
        {
            node.Left ??= new Node();
            Insert(node.Left, l, mid, high);
        }
        else if (high.Eval(r) < low.Eval(r))
        {
            node.Right ??= new Node();
            Insert(node.Right, mid + 1, r, high);
        }
    }

    public long Query(long x) => Query(_root, _xMin, _xMax, x);

    private static long Query(Node node, long l, long r, long x)
    {
        long best = node.Line.Eval(x);
        if (l == r) return best;
        long mid = l + (r - l) / 2;
        if (x <= mid && node.Left is not null)
            best = Math.Min(best, Query(node.Left, l, mid, x));
        if (x > mid && node.Right is not null)
            best = Math.Min(best, Query(node.Right, mid + 1, r, x));
        return best;
    }
}
```

## Complexity

| Aspect | Bound |
|--------|-------|
| Insert | `O(log C)` |
| Query | `O(log C)` |
| Space | `O(n log C)` worst case, `O(n)` lines stored in practice |

`C` is the size of the `x` domain. The tree is usually built lazily (nodes created on demand), which keeps memory proportional to the number of inserted lines times the depth.

## When to Use It

- Dynamic programming optimisations where the transition is `dp[i] = min_j (m[j] * x[i] + b[j])`, e.g. the classic "Batch Scheduling" / convex hull trick with lines added online.
- Any problem where lines arrive over time and point queries interleave with insertions; a static convex hull trick is faster but requires all lines up front and sorted slopes.
- For maximum queries, negate the lines (or flip the comparisons). For floating-point `x`, use a fixed interval with a depth limit instead of integer midpoints.

## Key Takeaways

- A Li Chao tree stores one line per segment-tree node: the line best at the node's midpoint.
- Two lines cross at most once, so an inserted line only needs to descend into the half where it can still win, giving `O(log C)` insert and query.
- In the worked example, `y = 2x + 1` and `y = -x + 5` cross at `x = 4/3`; the minimum at `x = 2` is `3` and at `x = 10` is `-5`.
- Build nodes lazily to keep memory proportional to the lines actually inserted.
- It is the online version of the convex hull trick: use it when lines arrive in arbitrary order and queries interleave with insertions.
