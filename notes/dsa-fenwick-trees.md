# Fenwick Trees (Binary Indexed Trees)

A Fenwick tree, also called a Binary Indexed Tree (BIT), is a data structure that supports point updates and prefix-sum queries on an array, both in `O(log n)` time, using only `O(n)` extra space. It is the simplest structure that beats the naive `O(n)` prefix-sum recomputation, and it is much easier to implement correctly than a segment tree for the same job.

## The Idea

Store the array in a tree array `tree[1..n]` where each entry holds the sum of a small block of the original array. The block size for index `i` is `lowbit(i)` — the largest power of two dividing `i`, computed as `i & -i`. So `tree[i]` is the sum of `lowbit(i)` elements ending at position `i`.

- `tree[1]` holds just `a[1]` (block size 1).
- `tree[2]` holds `a[1] + a[2]` (block size 2).
- `tree[4]` holds `a[1] + a[2] + a[3] + a[4]` (block size 4).
- `tree[6]` holds `a[5] + a[6]` (block size 2).

A prefix sum walks down by subtracting `lowbit(i)` at each step, collecting `O(log n)` blocks that tile the prefix exactly. A point update walks up by adding `lowbit(i)`, touching every block that contains the updated index.

## Operations

```csharp
public sealed class FenwickTree
{
    private readonly long[] _tree;
    private readonly int _n;

    public FenwickTree(int n)
    {
        _n = n;
        _tree = new long[n + 1]; // 1-indexed; index 0 unused
    }

    // Add delta to element at 1-based index i.
    public void Add(int i, long delta)
    {
        for (; i <= _n; i += i & -i)
            _tree[i] += delta;
    }

    // Sum of a[1..i].
    public long PrefixSum(int i)
    {
        long sum = 0;
        for (; i > 0; i -= i & -i)
            sum += _tree[i];
        return sum;
    }

    // Sum of a[l..r].
    public long RangeSum(int l, int r) => PrefixSum(r) - PrefixSum(l - 1);
}
```

Both loops run `O(log n)` iterations because each step strips or adds one set bit of the index.

## Building in O(n)

Adding each element one by one costs `O(n log n)`, but a linear build exists: copy the array into `tree`, then for each `i` propagate `tree[i]` into `tree[i + lowbit(i)]` if that index is in range. Each entry is moved once.

```csharp
public static FenwickTree Build(long[] a) // a is 1-indexed, a[0] unused
{
    var bit = new FenwickTree(a.Length - 1);
    for (int i = 1; i < a.Length; i++)
    {
        bit._tree[i] += a[i];
        int j = i + (i & -i);
        if (j < a.Length)
            bit._tree[j] += bit._tree[i];
    }
    return bit;
}
```

## Worked Example

Array, 1-indexed: `[3, 2, -1, 6, 5, 4, -3, 3]`.

Prefix sums by hand: `P(1)=3`, `P(2)=5`, `P(3)=4`, `P(4)=10`, `P(5)=15`, `P(6)=19`, `P(7)=16`, `P(8)=19`.

The tree array is:

| i | lowbit | tree[i] | covers |
|---|--------|---------|--------|
| 1 | 1 | 3 | a1 |
| 2 | 2 | 5 | a1..a2 |
| 3 | 1 | -1 | a3 |
| 4 | 4 | 10 | a1..a4 |
| 5 | 1 | 5 | a5 |
| 6 | 2 | 9 | a5..a6 |
| 7 | 1 | -3 | a7 |
| 8 | 8 | 19 | a1..a8 |

Query `RangeSum(2, 5) = P(5) - P(1) = 15 - 3 = 12`. Check directly: `2 + (-1) + 6 + 5 = 12`. ✓

Now update index 3 by `+2` (so `a[3]` becomes `1`). The update touches indices `3 → 4 → 8` (each step adds `lowbit`): `tree[3]` becomes `1`, `tree[4]` becomes `12`, `tree[8]` becomes `21`.

Re-query: `P(5)` is now `17`, and `RangeSum(2, 5) = 17 - 3 = 14`. Check directly: `2 + 1 + 6 + 5 = 14`. ✓ Total sum is now `21`.

## Range Update, Point Query

The same structure supports a different pair of operations: add `v` to a whole range `[l, r]` and read a single element. Treat the tree as a difference array — `Add(l, v)`, `Add(r + 1, -v)` — and a point query is just `PrefixSum(i)`. This variant is common for range-add workloads like applying a bonus to a contiguous block of scores.

Range update *and* range sum together needs two Fenwick trees; that is a standard extension, not a different structure.

## When to Use It

- Frequency tables with updates (inversion counting, order statistics).
- Running totals over a stream where old values change.
- Anywhere a segment tree would work but only sums are needed — the BIT is shorter, faster, and uses half the memory.

## Key Takeaways

- A Fenwick tree gives point update and prefix sum in `O(log n)` with `O(n)` space and a tiny constant.
- `tree[i]` stores the sum of `lowbit(i)` elements ending at `i`; queries walk down by `i -= i & -i`, updates walk up by `i += i & -i`.
- Range sums are a difference of two prefix sums: `Sum(l, r) = P(r) - P(l - 1)`.
- Build in `O(n)` by propagating each entry once to `i + lowbit(i)`.
- The same structure flips to range-update / point-query by storing a difference array.
