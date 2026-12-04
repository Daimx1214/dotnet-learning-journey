# Alien Trick (Lagrangian Relaxation)

## The Problem

You have a DP that maximises a value while selecting items, but with an exact-count constraint: select exactly `k` items. Adding a dimension for the count makes the DP `O(n * k)`, which is too slow when `k` is large. The Alien trick (also called Lagrangian relaxation or WQS binary search) removes the count dimension: add a penalty `lambda` per selected item, maximise `value - lambda * count`, and binary-search `lambda` until the optimal solution selects exactly `k` items.

This works when the count of selected items is monotone non-increasing in `lambda` and the value function is concave in the count — the classic case is when the DP has the "Alien" property (the trade-off curve between count and value is concave). The answer is then `best(lambda) + lambda * k` for the `lambda` where the count crosses `k`. Tie-breaking matters: when several solutions tie on the penalised value, prefer the one with more items (or fewer, depending on the search direction) so the binary search converges cleanly.

## Worked Example

Items with values `[10, 9, 1, 1]`; select exactly `k = 2` items to maximise the sum. The true answer is `10 + 9 = 19`.

Penalise each selected item by `lambda` and maximise `sum - lambda * count` (equivalently, pick the items with positive adjusted value `v - lambda`, since items are independent here):

| lambda | Adjusted values | Items picked | Count | Penalised value | Recovered sum |
|--------|-----------------|--------------|-------|-----------------|---------------|
| 0 | 10, 9, 1, 1 | all 4 | 4 | 21 | 21 + 0 = 21 |
| 5 | 5, 4, -4, -4 | 10, 9 | 2 | 9 | 9 + 2 * 5 = 19 |
| 8.5 | 1.5, 0.5, -7.5, -7.5 | 10, 9 | 2 | 2 | 2 + 2 * 8.5 = 19 |
| 9 | 1, 0, -8, -8 | 10 (tie: 9 gives 0, indifferent) | 1 or 2 | 1 | 1 + 2 * 9 = 19 |

Check the counts: at `lambda = 0` all four adjusted values are positive, so 4 items. At `lambda = 5`, only 10 and 9 stay positive, so 2 items. At `lambda = 9`, the item worth 9 has adjusted value exactly 0, so the count is ambiguous between 1 and 2 — with "prefer more items on ties" the count is 2, which is exactly `k`.

The count drops from 4 to 2 to 1 as `lambda` grows, crossing `k = 2` for `lambda` in `[5, 9]`. Pick any `lambda` in that range, e.g. `lambda = 5`: penalised value 9, recovered answer `9 + 2 * 5 = 19`, matching the true optimum `10 + 9 = 19`.

In a real DP the items are not independent (e.g. you cannot take two adjacent items), but the same table applies: run the DP once per `lambda`, read off the count, and binary-search `lambda` until the count equals `k`.

## Implementation Sketch

```csharp
// Returns (penalised value, item count) for a given lambda.
// Solve() is the underlying DP with each item's value reduced by lambda.
static (long Value, int Count) SolveWithLambda(long lambda)
{
    // Example: weighted selection where items are independent.
    // In a real problem this is the DP with value[i] - lambda per item.
    long value = 0;
    int count = 0;
    foreach (long v in new long[] { 10, 9, 1, 1 })
    {
        // Tie-break: take the item when adjusted value >= 0,
        // preferring MORE items so the count function is well-defined.
        if (v - lambda >= 0) { value += v - lambda; count++; }
    }
    return (value, count);
}

static long AlienTrick(int k)
{
    long lo = -1, hi = 1_000_000_000; // lambda range; count(lo) >= k, count(hi) < k
    while (lo + 1 < hi)
    {
        long mid = lo + (hi - lo) / 2;
        var (_, count) = SolveWithLambda(mid);
        if (count >= k) lo = mid;
        else hi = mid;
    }
    var (value, _) = SolveWithLambda(lo);
    return value + lo * k; // add the penalty back for exactly k items
}
```

The binary search needs `O(log range)` DP runs, so the total is `O(log range * DP)`, far cheaper than `O(n * k)` when `k` is large.

## Complexity

| Aspect | Bound |
|--------|-------|
| Without the trick | `O(n * k)` time, `O(n * k)` space |
| With the Alien trick | `O(log range * DP)` time, `O(n)` space |

## When to Use It

- "Select exactly `k` items" DP where the count dimension is the bottleneck: taking exactly `k` non-overlapping segments, choosing exactly `k` vertices, or partitioning into exactly `k` groups when the underlying DP is `O(n)` per `lambda`.
- Whenever the penalised DP's optimal count is monotone in `lambda`. If the value-vs-count curve is not concave, the trick fails and no `lambda` yields exactly `k` items — then the count dimension is unavoidable.

## Key Takeaways

- The Alien trick replaces an exact-count constraint with a per-item penalty `lambda`, turning an `O(n * k)` DP into `O(log range)` runs of an `O(n)` DP.
- The selected count is monotone non-increasing in `lambda`; binary-search `lambda` until the count equals `k`, then recover the answer as `best(lambda) + lambda * k`.
- In the worked example (values `[10, 9, 1, 1]`, `k = 2`), `lambda = 5` gives penalised value 9 and recovered answer `9 + 2 * 5 = 19`, matching the true optimum `10 + 9`.
- Tie-breaking is essential: on equal penalised value, prefer more items (or fewer) consistently, or the count function jumps and the binary search misses `k`.
- The trick only works when the value-vs-count trade-off is concave; otherwise no `lambda` produces exactly `k` items.
