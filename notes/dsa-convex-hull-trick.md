# Convex Hull Trick

## The Problem

You have a set of lines `y = m * x + b` and many queries: given `x`, find the minimum (or maximum) value of `y` over all lines. Checking every line per query costs `O(n)` per query. The Convex Hull Trick (CHT) answers each query in `O(log n)` or even `O(1)` amortised, by keeping only the lines that can ever win and discarding the rest.

The classic use case is optimising a dynamic programming recurrence of the form:

```text
dp[i] = min over j < i of (dp[j] + m[j] * x[i] + b[j])
```

Each `j` contributes one line (`m = m[j]`, `b = dp[j] + b[j]`), and `dp[i]` is one query at `x = x[i]`. Without CHT this is `O(n^2)`; with CHT it is `O(n log n)` or `O(n)`.

## When Lines Can Be Discarded

For minimum queries, plot the lines. The lower envelope — the lowest value at each `x` — is a convex, piecewise-linear curve made of segments of some of the lines. A line that never lies on the lower envelope can be discarded forever. Whether a line is on the envelope depends only on its intersections with its neighbours.

Add lines in order of slope. For minimum queries with **decreasing slopes** and queries in **increasing `x`**, the lines that form the lower envelope appear in the same order they were added, and the best line only moves forward as `x` grows. That lets both insertion and query run in amortised `O(1)` with a deque: append a line at the back (dropping lines it makes redundant), and pop from the front while the next line is better at the current `x`.

## Worked Example: Three Lines, Three Queries

Lines: `L1: y = 2x + 1`, `L2: y = -x + 5`, `L3: y = x - 2`.

Evaluate each line at each query point:

| x | L1: 2x + 1 | L2: -x + 5 | L3: x - 2 | Minimum |
|---|-----------|-----------|----------|---------|
| 0 | 1 | 5 | -2 | **-2** (L3) |
| 3 | 7 | 2 | 1 | **1** (L3) |
| 6 | 13 | -1 | 4 | **-1** (L2) |

Check the intersections to see why all three lines matter:

- L1 and L3 meet where `2x + 1 = x - 2`, i.e. `x = -3`. For `x > -3`, L3 is below L1.
- L3 and L2 meet where `x - 2 = -x + 5`, i.e. `x = 3.5`. For `x > 3.5`, L2 is below L3.
- L1 and L2 meet where `2x + 1 = -x + 5`, i.e. `x = 4/3`, but L3 is below both of them there (at `x = 4/3`, L3 gives `-2/3`, L1 and L2 give `11/3`), so that intersection is never on the lower envelope.

So the lower envelope is L1 for `x < -3`, L3 for `-3 < x < 3.5`, and L2 for `x > 3.5`. The table confirms it: L3 wins at `x = 0` and `x = 3`, L2 wins at `x = 6`. No line is redundant here; in general, a line whose two neighbour-intersections are out of order is discarded.

## Monotonic vs General Case

| Situation | Structure | Cost per operation |
|-----------|-----------|--------------------|
| Slopes added in order, queries in order | Deque (amortised) | `O(1)` |
| Slopes added in order, queries arbitrary | Binary search on intersection points | `O(log n)` |
| Slopes and queries arbitrary | Li Chao segment tree | `O(log C)` per operation, `C` = x-range |

The deque version only works when both the slopes and the query `x` values are monotonic in the same run. If either order is broken — lines arrive in random slope order, or queries jump around — use a Li Chao tree instead: it stores one line per segment-tree node over the `x` range and inserts each new line in `O(log C)` by pushing the worse line down to the half where it can still win.

## Implementation Sketch (Monotonic, Minimum)

```csharp
// Minimum queries, lines added in decreasing slope order,
// queries in increasing x. All arithmetic in long to avoid overflow.
sealed class ConvexHullTrick
{
    private readonly List<(long M, long B)> _lines = new();
    private int _head;

    // l2 is unnecessary if intersection(l1, l2) >= intersection(l2, l3).
    // Cross-multiplied to stay in integers: (b2-b1)*(m2-m3) >= (b3-b2)*(m1-m2).
    private static bool IsBad((long M, long B) l1, (long M, long B) l2, (long M, long B) l3) =>
        (l2.B - l1.B) * (l2.M - l3.M) >= (l3.B - l2.B) * (l1.M - l2.M);

    public void AddLine(long m, long b)
    {
        var line = (M: m, B: b);
        while (_lines.Count - _head >= 2 &&
               IsBad(_lines[^2], _lines[^1], line))
            _lines.RemoveAt(_lines.Count - 1);
        _lines.Add(line);
    }

    public long Query(long x)
    {
        while (_lines.Count - _head >= 2 &&
               Eval(_lines[_head], x) >= Eval(_lines[_head + 1], x))
            _head++;
        return Eval(_lines[_head], x);
    }

    private static long Eval((long M, long B) line, long x) => line.M * x + line.B;
}
```

The `IsBad` test compares intersection points without division: with decreasing slopes the denominators are positive, so the inequality keeps its direction. For maximum queries, reverse the comparison (or negate all `m` and `b` and take the minimum).

## Complexity

| Aspect | Monotonic deque | Li Chao tree |
|--------|----------------|--------------|
| Add line | `O(1)` amortised | `O(log C)` |
| Query | `O(1)` amortised | `O(log C)` |
| Space | `O(n)` | `O(C)` nodes in the worst case, `O(n log C)` with a dynamic tree |

## Key Takeaways

- The Convex Hull Trick turns `min over lines of (m * x + b)` from `O(n)` per query into `O(log n)` or `O(1)` amortised, by keeping only the lines on the lower (or upper) envelope.
- With slopes added in order and queries in order, a deque gives amortised `O(1)` insertion and query; a line is dropped when its intersections with its neighbours are out of order.
- In the worked example, L1 (`2x + 1`), L3 (`x - 2`) and L2 (`-x + 5`) give minima -2 at `x = 0`, 1 at `x = 3`, and -1 at `x = 6`; the envelope switches from L3 to L2 at `x = 3.5`.
- If slopes or queries arrive in arbitrary order, use a Li Chao segment tree instead of the deque — `O(log C)` per operation over the `x` range.
- The main application is DP optimisation: recurrences like `dp[i] = min_j (dp[j] + m[j] * x[i] + b[j])` drop from `O(n^2)` to `O(n)` or `O(n log n)`.
- Use `long` arithmetic: `m * x` overflows `int` easily, and the cross-multiplied redundancy test multiplies differences, so the intermediate values grow fast.
