# Median of Medians: Guaranteed Linear-Time Selection

Quickselect finds the k-th smallest element by partitioning around a pivot and recursing into only
one side. With a good pivot it runs in O(n) on average, but a bad pivot (always the smallest
element, say) makes it O(n^2). The median-of-medians algorithm, also called BFPRT after its five
inventors, removes the luck: it chooses a pivot that is guaranteed to discard a constant fraction
of the input, so selection is O(n) in the worst case, not just on average.

## How it works

The pivot is chosen like this:

1. Split the array into groups of five (the last group may be smaller). 2. Sort each group and
take its median — the middle element. 3. Recursively find the median of those medians. That value
is the pivot. 4. Partition the array around the pivot, exactly as in quickselect. 5. Recurse into
the side that contains the k-th smallest element.

Why groups of five? The pivot is the median of about n/5 medians, so at least half of those
medians are less than or equal to it. Each such median has two smaller elements in its own group,
so at least roughly 3n/10 elements are guaranteed to be less than or equal to the pivot. By
symmetry, at least roughly 3n/10 are greater than or equal to it. Either way, the side we recurse
into holds at most about 7n/10 elements. Groups of three do not give a strong enough guarantee;
five is the smallest group size that makes the maths work.

## Worked example

Take the fifteen values `12, 3, 5, 7, 4, 19, 26, 2, 8, 15, 11, 1, 9, 6, 20` and find, say, the 9th
smallest.

- Groups of five, each sorted: `(3, 4, 5, 7, 12)`, `(2, 8, 15, 19, 26)`, and
  `(1, 6, 9, 11, 20)`. Their medians are 5, 15, and 9.
- The median of the medians `5, 15, 9` is **9**, so 9 is the pivot.
- Partitioning around 9 gives 8 elements smaller than it
  (`3, 5, 7, 4, 2, 8, 1, 6`) and 6 elements larger
  (`12, 19, 26, 15, 11, 20`). The pivot itself sits at rank 9.
- We wanted the 9th smallest, and the pivot is exactly that, so we stop: the
  answer is 9. Sorting confirms it: `1, 2, 3, 4, 5, 6, 7, 8, 9, 11, 12, 15, 19,
  20, 26`.

Notice the split is 8/6 — close to balanced. The guarantee says the larger side can hold at most
about 7n/10 = 10.5 elements here; in fact it holds 8.

## C# sketch

```csharp
static int Select(int[] a, int lo, int hi, int k) // k-th smallest, 0-based
{
    while (true)
    {
        if (hi - lo < 5) { Array.Sort(a, lo, hi - lo); return a[lo + k]; }
        int pivot = MedianOfMedians(a, lo, hi);
        int p = Partition(a, lo, hi, pivot); // pivot lands at index p
        int rank = p - lo;
        if (k == rank) return a[p];
        if (k < rank) hi = p;
        else { k -= rank + 1; lo = p + 1; }
    }
}

static int MedianOfMedians(int[] a, int lo, int hi)
{
    var medians = new List<int>();
    for (int i = lo; i < hi; i += 5)
    {
        int end = Math.Min(i + 5, hi);
        Array.Sort(a, i, end - i);
        medians.Add(a[i + (end - i) / 2]);
    }
    int[] m = medians.ToArray();
    return Select(m, 0, m.Length, m.Length / 2);
}
```

`Partition` is the usual quickselect partition that places the pivot value at its final sorted
position. The recursion only ever happens on the n/5 medians and on the surviving side of the
partition.

## Complexity, uses, and pitfalls

The recurrence is T(n) = T(n/5) + T(7n/10) + O(n). Because 1/5 + 7/10 = 9/10 < 1, this solves to
O(n) worst case. The constant factor is large, though: sorting groups, recursing, and partitioning
cost more per element than randomised quickselect, which is faster in practice and O(n) expected.
Median of medians matters where worst-case guarantees matter — for example, the `introselect`
strategy used in some standard libraries falls back to it when quickselect partitions look
degenerate, and it is the textbook answer to "selection in guaranteed linear time".

Pitfalls to watch:

- Duplicates: partition must handle values equal to the pivot consistently, or
  the rank arithmetic breaks. A three-way partition avoids pathological cases.
- The algorithm mutates the array. Copy first if the original order matters.
- Small inputs: below a threshold, just sort — the group machinery is overhead.
- It finds one order statistic. If you need several, sorting once may be cheaper.

## Key Takeaways

- Median of medians picks a pivot that discards at least ~3n/10 elements per round.
- Groups of five are the smallest size that makes the linear-time proof work.
- Worst case is O(n), but constants are high; randomised quickselect is usually
  faster in practice.
- Libraries use it as a fallback when quickselect partitions degenerate.
