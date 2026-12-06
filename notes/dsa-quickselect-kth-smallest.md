# Quickselect — Kth Smallest Element in O(n)

Quickselect finds the kth smallest element of an unsorted array
without sorting it. It is quicksort with one change: after
partitioning, recurse into only the side that contains `k`. The
average time is O(n); the worst case is O(n²) on adversarial input,
and median-of-medians fixes that to O(n) worst case.

## The Algorithm

Partition the array around a pivot (Lomuto: elements smaller than
the pivot go left). The pivot lands at its final sorted position
`p`. If `p == k - 1`, the pivot *is* the answer. If `p > k - 1`,
the answer is in the left part; otherwise it is in the right part
(with `k` adjusted). Each step discards a fraction of the array on
average, so the total work is `n + n/2 + n/4 + ... = 2n`, linear.

```csharp
// k is 1-based: Quickselect(a, 1) is the minimum.
static int Quickselect(int[] a, int k)
{
    int lo = 0, hi = a.Length - 1;
    while (true)
    {
        int p = Partition(a, lo, hi);
        if (p == k - 1) return a[p];
        if (p > k - 1) hi = p - 1;
        else lo = p + 1;
    }
}

// Lomuto partition: pivot is a[hi]; returns its final index.
static int Partition(int[] a, int lo, int hi)
{
    int pivot = a[hi];
    int i = lo;
    for (int j = lo; j < hi; j++)
    {
        if (a[j] < pivot)
        {
            (a[i], a[j]) = (a[j], a[i]);
            i++;
        }
    }
    (a[i], a[hi]) = (a[hi], a[i]);
    return i;
}
```

## Worked Example

```
a = [7, 10, 4, 3, 20, 15],  sorted = [3, 4, 7, 10, 15, 20]
k = 1 -> 3        k = 3 -> 7        k = 6 -> 20
```

Partition with pivot 15: `[7, 10, 4, 3]` stay left, 15 lands at
index 4. `k = 3` means index 2, which is left of 4, so recurse on
`[7, 10, 4, 3]` — the next pivot (3) lands at index 0, and `k = 3`
is to the right, so the search continues in `[10, 4, 7]` and finds
7 after one more partition.

## Pivot Choice

- **Last element** (above): simple, but sorted or reverse-sorted
  input degrades to O(n²) — the partition peels off one element
  per step.
- **Random pivot:** pick a random index and swap it to `hi` first.
  Expected O(n) on every input; this is the practical default.
- **Median of three:** pivot on the median of `a[lo]`, `a[mid]`,
  `a[hi]`. Cheap insurance against sorted input.
- **Median of medians:** groups of 5, median of medians as pivot.
  Guarantees a 30/70 split and O(n) worst case, but the constant
  factor is high — mostly a theory answer, rarely the practical one.

## Duplicates

With many equal elements, Lomuto's strict `<` comparison puts all
equals on the right of the pivot, which can degrade the split.
A three-way (Dutch national flag) partition — `<`, `=`, `>` — keeps
the equal block in the middle and returns immediately when `k`
falls inside it. Use it when the input has heavy duplication.

## When to Use It

- "Kth smallest / largest" queries on a static array — the classic
  interview problem, and the core of median finding.
- Finding the median without a full sort (e.g. for statistics over
  a large stream sample).
- Top-k selection: quickselect to the kth element, then take the
  partition as the top k — O(n) instead of O(n log n) sorting.

## Comparison

| Approach | Time | Notes |
| --- | --- | --- |
| Full sort, take `a[k-1]` | O(n log n) | Simplest; fine for small n |
| Quickselect (random pivot) | O(n) expected | Mutates the array |
| Min-heap of size k | O(n log k) | Does not mutate; good for streams |
| `PriorityQueue` top-k | O(n log k) | The .NET idiom for streaming top-k |
| Median of medians | O(n) worst case | High constant; rarely needed |

Quickselect mutates the input array — copy it first if the order
matters. And when `k` is small and the input is a stream rather
than an array, a heap of size `k` is the better tool.

## Key Takeaways

- Partition once, then recurse into only the side that contains
  `k` — the work sums to O(n) on average.
- A random pivot (or median of three) is the practical default;
  median of medians gives O(n) worst case at a high constant cost.
- With heavy duplication, use a three-way partition so `k` can land
  inside the equal block and return immediately.
- Quickselect mutates the input array — copy it first when the
  order matters.
- For streaming top-k, a heap of size `k` is the better tool; for a
  static array, quickselect wins.
