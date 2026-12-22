# Introselect: Selection with a Safety Net

Introselect finds the k-th smallest element of an array — the median, the 90th percentile, the
10th smallest — without fully sorting it. It is the selection analogue of introsort: start with
quickselect, which is fast in practice, but watch its recursion depth, and if it degenerates,
switch to a guaranteed-linear algorithm. C++ `std::nth_element` and similar library routines are
built on this idea.

## The pieces

**Quickselect** is quicksort that only recurses into one side. Pick a pivot, partition the array
so smaller elements go left and larger go right, and note the pivot's final index `p`. If `p ==
k`, done. If `k < p`, the answer is in the left part; otherwise it is in the right part. Expected
time is O(n), because each round discards a constant fraction on average. The catch: consistently
bad pivots (already-sorted input with a naive pivot choice) degrade it to O(n²).

**Median-of-medians** (the BFPRT algorithm) guarantees a good pivot. Split the array into groups
of five, take each group's median, then recursively find the median of those medians. That pivot
is guaranteed to discard at least roughly 30% of the array each round, giving worst-case O(n) —
but with constants too large to beat quickselect on ordinary data.

**Introselect** combines them: run quickselect, but track depth. If the depth exceeds a limit such
as `2 * floor(log2 n)` — evidence that pivots are going badly — switch the remaining subproblem to
median-of-medians. Best case stays quickselect-fast; worst case stays O(n).

## Worked example

Find the element that belongs at index 5 (0-based) in this 16-element array — the 6th smallest:

```text
[7, 2, 9, 4, 8, 3, 6, 5, 1, 10, 12, 11, 14, 13, 16, 15]
```

Sorted, the array is `1..16`, so the answer should be 6. The depth limit is `2 * floor(log2 16) =
2 * 4 = 8` partition rounds before introselect would fall back. One possible quickselect run,
pivoting on the last element:

1. Pivot 15 partitions into 14 smaller elements, then 15, then 16. Pivot
   index 14 > 5, so recurse left into the first 14 elements. Depth 1.
2. Pivot (last of that range) 14: 13 smaller elements, pivot index 13 > 5,
   recurse left. Depth 2.
3. Continuing this way is exactly the degenerate pattern the depth limit
   exists to catch — each round discards only one element. With a smarter
   pivot (median-of-three: first, middle, last), the first pivot would be
   the median of 7, 5 and 15, which is 7; partitioning around 7 puts it at
   index 6, one step from the target, and the next round finishes.

Either way the result is 6, but only the depth guard makes the bad-pivot path safe: after 8
unproductive rounds, median-of-medians takes over and guarantees each further round discards a
constant fraction.

For the fallback's pivot quality, consider 20 values grouped by five: `[12,3,5,7,19] [26,4,8,15,2]
[9,11,6,14,1] [20,17,13,10,18]`. Group medians are 7, 8, 9 and 17; the median of those is 9. In
the full sorted order 9 sits at index 8 of 20, so partitioning around it discards at least the 8
smaller or 11 larger elements — never a near-empty side.

## C# implementation sketch

```csharp
public static int Introselect(int[] a, int k)
{
    int lo = 0, hi = a.Length - 1;
    int depthLimit = 2 * (int)Math.Log2(a.Length);
    while (true)
    {
        if (lo == hi) return a[lo];
        int pivotIndex = depthLimit-- > 0
            ? Partition(a, lo, hi)              // quickselect step
            : MedianOfMediansPartition(a, lo, hi);
        if (pivotIndex == k) return a[k];
        if (k < pivotIndex) hi = pivotIndex - 1;
        else lo = pivotIndex + 1;
    }
}

private static int Partition(int[] a, int lo, int hi)
{
    int pivot = a[hi], i = lo;
    for (int j = lo; j < hi; j++)
        if (a[j] < pivot) (a[i], a[j]) = (a[j], a[i++]);
    (a[i], a[hi]) = (a[hi], a[i]);
    return i;
}
```

`MedianOfMediansPartition` groups by five, moves each group median to the front, recursively
selects their median as pivot, then partitions as above.

## Complexity, use cases, and pitfalls

- Expected O(n) time, worst-case O(n) thanks to the fallback; O(1) extra
  space besides the fallback's recursion. Sorting first would cost
  O(n log n) — wasteful when only one rank is needed.
- The array is rearranged in place. Callers who need the original order
  must copy first. Afterwards, everything before index `k` is ≤ `a[k]` and
  everything after is ≥ `a[k]`, which is often useful by itself (top-k
  queries, percentile splits).
- Duplicates need care: a two-way partition can degenerate when many values
  equal the pivot. A three-way (Dutch national flag) partition fixes that.
- The depth limit is a heuristic, not magic: too small and the slow
  fallback triggers on healthy inputs; too large and bad inputs waste time
  before rescue. `2 * floor(log2 n)` is the conventional choice.

Use introselect for medians, percentiles, and "k-th largest" queries on large arrays where a full
sort is overkill.

## Key Takeaways

- Quickselect finds the k-th element in expected O(n) by recursing one side.
- Bad pivots make quickselect O(n²); median-of-medians guarantees O(n).
- Introselect runs quickselect with a depth limit, then falls back.
- Result: fast in practice, linear in the worst case, in place.
- It is the algorithm behind `std::nth_element`-style library calls.
