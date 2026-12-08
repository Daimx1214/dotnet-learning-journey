# Segment Tree Beats

A plain lazy segment tree handles range add, range assign, and
range min/max in O(log n) per operation. It fails on **range
chmin / chmax**: setting `a[i] = min(a[i], x)` for every element
in a range. Pushing the operation down to every leaf costs O(n),
and a single lazy tag cannot represent it, because the effect
depends on each element's current value.

**Segment Tree Beats** (introduced by I. S. B. in AtCoder Library
Practice Contest solutions, and popularised by the AtCoder Library)
solves this by storing extra information at each node so that a
chmin can often be applied to a whole segment in O(1) without
going deeper.

## The Extra State

Each node stores, besides the range sum:

- `mx` — the maximum value in the segment.
- `se` — the **second** maximum value (the largest value strictly
  smaller than `mx`; `-inf` if all values are equal).
- `cnt` — how many elements equal `mx`.

With these three, a range chmin with value `x` can be applied to
a node directly whenever `se < x < mx`: only the elements equal
to `mx` change, and they all become `x`. The sum changes by
`(mx - x) * cnt`, and `mx` becomes `x`. The second maximum and
the count stay valid, so the node's data remains correct.

```csharp
// Node data for one segment-tree node.
struct Node
{
    public long Sum;
    public int Mx;   // maximum value in the segment
    public int Se;   // second maximum, or int.MinValue if none
    public int Cnt;  // how many elements equal Mx
}

// Apply chmin(x) to a whole node. Caller must guarantee
// node.Se < x && x < node.Mx.
static void ApplyChmin(ref Node node, int x)
{
    node.Sum -= (long)(node.Mx - x) * node.Cnt;
    node.Mx = x;
}
```

## The Three Cases

When a chmin with value `x` reaches a node, exactly one of
these holds:

1. `x >= node.Mx` — nothing in this segment exceeds `x`; stop.
2. `node.Se < x < node.Mx` — apply directly with `ApplyChmin`
   as above; stop.
3. `x <= node.Se` — the operation may affect elements below the
   maximum, so push the node's pending chmin to the children and
   recurse. After the children change, pull the node up again
   (recompute sum, max, second max, count from the children).

Case 2 is the whole trick: it is the only reason the structure
is faster than pushing to the leaves. The symmetric structure
with minimum, second minimum, and count of minimum gives range
**chmax**. A node that tracks both ends supports both operations
plus range sum.

```csharp
// Range chmin on [ql, qr]. push propagates a stored lazy chmin.
static void RangeChmin(Node[] tree, int[] lazy, int idx, int l, int r,
                       int ql, int qr, int x)
{
    if (r < ql || qr < l || tree[idx].Mx <= x) return;
    if (ql <= l && r <= qr && tree[idx].Se < x)
    {
        ApplyChmin(ref tree[idx], x);
        lazy[idx] = Math.Min(lazy[idx], x);
        return;
    }
    Push(tree, lazy, idx);
    int mid = (l + r) / 2;
    RangeChmin(tree, lazy, idx * 2, l, mid, ql, qr, x);
    RangeChmin(tree, lazy, idx * 2 + 1, mid + 1, r, ql, qr, x);
    Pull(tree, idx);
}
```

## Worked Example

Array `a = [5, 3, 8, 8, 2]`, sum `26`. Apply `chmin(0, 4, 6)`:
set every element larger than 6 to 6.

- The root covers the whole array: `mx = 8`, `se = 5`, `cnt = 2`.
- `x = 6` satisfies `se (5) < 6 < mx (8)`, so case 2 applies.
- `sum = 26 - (8 - 6) * 2 = 22`, `mx` becomes `6`.

Result: `[5, 3, 6, 6, 2]`, sum `22`, in O(1) at the root — no
descent to the leaves. A plain lazy tree would have visited both
`8`s individually.

Now apply `chmin(0, 4, 4)`: the root has `mx = 6`, `se = 5`,
and `x = 4 <= se`, so case 3 applies and the operation recurses
into the children, where it eventually hits leaves and case-2
nodes. Result: `[4, 3, 4, 4, 2]`, sum `17`. Check:
`4 + 3 + 4 + 4 + 2 = 17`.

## Amortized Complexity

A single chmin can cost O(n) in the worst case (case 3 all the
way down). The key result is that the **amortized** cost over a
sequence of operations is O(log n) per operation, giving
**O((n + q) log n)** total for `q` operations. The intuition is
a potential argument: every time case 3 forces a descent, the
second maximum of some node drops, and it can only drop O(log
maxA) times before the values in that segment collapse toward a
constant; the total work charged to those drops is bounded.

In practice this means segment tree beats is fast for the
operations it supports, but it is not a worst-case guarantee per
operation the way a lazy segment tree is.

## When It Beats a Lazy Segment Tree

- Range chmin / chmax combined with range sum, range min, or
  range max queries. A lazy tree cannot do these at all without
  O(n) worst-case updates.
- Problems with "cap the values" semantics: clamping scores,
  limiting heights, discounting prices down to a ceiling.
- Maintaining a histogram-like structure where values only move
  in one direction per operation.

## Trade-Offs

- More state per node (max, second max, count, and the mirror
  image for chmax), so the implementation is longer and easier
  to get wrong than a lazy tree.
- No worst-case per-operation bound: an adversarial sequence can
  still hit O(n) on a single operation, even though the
  amortized bound holds.
- Range add composes with chmin/chmax, but each added operation
  type multiplies the bookkeeping. Keep the node minimal for the
  operations actually needed.

## Key Takeaways

- Segment tree beats stores max, second max, and the count of
  the maximum at each node, which lets a range chmin apply in
  O(1) whenever `se < x < mx`.
- A chmin does nothing when `x >= mx`, applies directly when
  `se < x < mx`, and recurses only when `x <= se`.
- The amortized cost is O(log n) per operation, so `q`
  operations cost O((n + q) log n) overall.
- On `[5, 3, 8, 8, 2]`, `chmin(0, 4, 6)` gives `[5, 3, 6, 6, 2]`
  with sum 22 in O(1) at the root, and a further `chmin(0, 4, 4)`
  gives sum 17.
- Use it when range chmin/chmax plus range sum is the core
  operation; a plain lazy segment tree cannot do that
  efficiently.
