# Mo's Algorithm with Updates

## The Problem

Mo's algorithm answers many offline range queries on a static array in `O((n + q) * sqrt(n))` by reordering the queries and moving two pointers. When the array also has point updates interleaved with the queries, the classic version breaks. Mo's algorithm with modifications (updates) adds a third dimension — time — and sorts queries by `(block of l, block of r, time)`, moving three pointers: `l`, `r`, and the current time `t`.

Each update is recorded as a change from an old value to a new value at a position. Moving `t` forward applies the next update; moving it backward reverts it. The query answer is maintained incrementally as the pointers move, just like in classic Mo's.

## Complexity and Block Size

With block size `B = n^(2/3)`, the complexity is `O((n + q)^(5/3))`. The reasoning: sorting by `(l-block, r-block, time)` means the `l` pointer moves `O(n / B)` blocks times `O(q)` queries, the `r` pointer moves `O(B)` per query within a block pair, and the time pointer amortises across the ordering. Balancing the three terms gives `B = n^(2/3)` and total `O((n + q) * n^(2/3))`, often written as `O((n + q)^(5/3))`.

Concrete block sizes for `B = n^(2/3)`:

| n | Block size |
|---|------------|
| 1,000 | 100 |
| 100,000 | 2,154 |
| 1,000,000 | 10,000 |

Check: `1,000,000^(2/3) = (10^6)^(2/3) = 10^4 = 10,000`. And `100,000^(2/3) = (10^5)^(2/3) = 10^(10/3) ≈ 2,154`. These are the cube-root-squared values; using `n^(2/3)` rather than the classic `sqrt(n)` is what keeps the time pointer cheap.

## Worked Example

Array `[5, 1, 4, 1, 5]`, query: number of distinct values in a range, with updates interleaved.

Operations in order:

| Time | Operation | Array after |
|------|-----------|-------------|
| 0 | — | [5, 1, 4, 1, 5] |
| 1 | update position 2: 4 -> 1 | [5, 1, 1, 1, 5] |
| 2 | query [0, 4] | distinct = {5, 1} = 2 |
| 3 | update position 0: 5 -> 4 | [4, 1, 1, 1, 5] |
| 4 | query [0, 4] | distinct = {4, 1, 5} = 3 |

Verify by hand: after the first update the array is `[5, 1, 1, 1, 5]`, whose distinct values are 5 and 1, so the query at time 2 returns 2. After the second update the array is `[4, 1, 1, 1, 5]`, distinct values 4, 1, 5, so the query at time 4 returns 3.

How Mo's processes this: the query at time 2 is recorded as `(l=0, r=4, t=1)` — one update applied. The query at time 4 is `(l=0, r=4, t=2)`. Sorting puts the `t=1` query first. The pointers start at `l=0, r=-1, t=0` (empty range, no updates applied). For the first query, `r` extends to 4, then `t` advances to 1, applying update 1: position 2 changes 4 -> 1, the frequency of 4 drops to 0, distinct count goes 3 -> 2. For the second query, `t` advances to 2, applying update 2: position 0 changes 5 -> 4, frequency of 5 drops to 0, distinct count goes 2 -> 3. Both answers match the hand computation.

## Implementation Sketch

```csharp
// Mo's algorithm with updates for range queries.
// Queries are sorted by (l-block, r-block, time); parity optimisation
// on the r-block (alternating time order) is commonly added.
sealed record Query(int L, int R, int Time, int Id);
sealed record Update(int Pos, int Prev, int Next);

static int[] MoWithUpdates(int[] a, List<Query> queries, List<Update> updates)
{
    int n = a.Length;
    int block = (int)Math.Pow(n, 2.0 / 3.0);
    if (block == 0) block = 1;

    var order = queries
        .OrderBy(q => q.L / block)
        .ThenBy(q => q.R / block)
        .ThenBy(q => q.Time)
        .ToList();

    var freq = new Dictionary<int, int>();
    int distinct = 0;
    int l = 0, r = -1, t = 0; // current range [l, r], t updates applied
    var cur = (int[])a.Clone();
    var answer = new int[queries.Count];

    void Add(int pos)
    {
        int v = cur[pos];
        freq.TryGetValue(v, out int c);
        if (c == 0) distinct++;
        freq[v] = c + 1;
    }

    void Remove(int pos)
    {
        int v = cur[pos];
        freq[v]--;
        if (freq[v] == 0) distinct--;
    }

    void ApplyUpdate(int time, bool forward)
    {
        var u = updates[time];
        int pos = u.Pos;
        // If the position is inside the current range, remove old, set new, add.
        if (l <= pos && pos <= r) Remove(pos);
        cur[pos] = forward ? u.Next : u.Prev;
        if (l <= pos && pos <= r) Add(pos);
    }

    foreach (var q in order)
    {
        while (l > q.L) { l--; Add(l); }
        while (r < q.R) { r++; Add(r); }
        while (l < q.L) { Remove(l); l++; }
        while (r > q.R) { Remove(r); r--; }
        while (t < q.Time) { ApplyUpdate(t, forward: true); t++; }
        while (t > q.Time) { t--; ApplyUpdate(t, forward: false); }
        answer[q.Id] = distinct;
    }
    return answer;
}
```

## Complexity

| Aspect | Bound |
|--------|-------|
| Time | `O((n + q)^(5/3))` with block size `n^(2/3)` |
| Space | `O(n + q)` |
| Classic Mo's (no updates) | `O((n + q) * sqrt(n))` |

## When to Use It

- Offline range queries (distinct count, frequency of most common element, range mode) on an array that also receives point updates.
- Problems where a Fenwick tree or segment tree cannot maintain the answer (e.g. distinct count and range mode have no easy merge operation).
- When updates are known offline in advance; Mo's with updates is an offline algorithm, so it cannot answer queries online as updates arrive.

## Key Takeaways

- Mo's with updates adds a time pointer to classic Mo's: queries are sorted by `(l-block, r-block, time)` and updates are applied or reverted as `t` moves.
- The optimal block size is `n^(2/3)`, giving `O((n + q)^(5/3))` total time; for `n = 1,000,000` the block size is 10,000.
- In the worked example, `[5, 1, 4, 1, 5]` with two updates yields distinct counts 2 then 3, verified by hand and by the pointer walk.
- Applying an update inside the current range means remove-then-add around the value change; outside the range it is just an array write.
- Use it when the query answer has no mergeable segment-tree form (distinct count, range mode); otherwise a segment tree is simpler and online.
