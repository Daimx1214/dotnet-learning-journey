# Timsort: Sorting by Exploiting Natural Runs

Timsort is a hybrid merge sort designed for real-world data, which is
rarely random: it contains already-sorted stretches. Instead of ignoring
that structure, Timsort finds those stretches, extends them to a minimum
length, and merges them efficiently. Tim Peters designed it for Python
in 2002.

## Natural runs

A *run* is a maximal contiguous segment that is already ordered, either
non-decreasing, or strictly decreasing (which is reversed in place to
make it non-decreasing; strictness keeps the sort stable, since equal
elements are never reversed past each other). Scanning for runs is O(n),
and if the whole array is one run, sorting finishes in O(n) with no
merging at all. That is Timsort's best case, and it is common in
practice: appending a few items to a sorted list and re-sorting is
nearly free.

## Minrun: the minimum run length

Short runs merge inefficiently, so runs shorter than a threshold called
*minrun* are extended to minrun elements using insertion sort. Minrun
is chosen based on n, typically in the range 32 to 64 for large arrays,
picked so that n / minrun is close to a power of two, which keeps the
merge tree balanced. For small arrays (under about 64 elements), minrun
is effectively n and the whole sort is just insertion sort.

## Binary insertion sort for short runs

Extending a run uses binary insertion sort: each new element's position
is found with binary search (O(log k) comparisons for a run of length
k), then elements shift to make room. For short runs the shifting is
cheap and cache-friendly, and comparisons, often the expensive part
with complex objects, are minimized.

## The merge stack and its invariants

Runs are pushed onto a stack as they are found. Merging is not done
immediately; instead, after each push, Timsort checks invariants on the
top three run lengths (call them X, Y, Z from third-from-top to top)
and merges while they are violated:

```text
len(X) > len(Y) + len(Z)
len(Y) > len(Z)
```

Maintaining these keeps run lengths growing roughly like Fibonacci
numbers down the stack, which bounds the stack depth to O(log n) and
guarantees merges happen between similarly sized runs, giving balanced
O(n log n) total merge cost. When input ends, remaining runs are merged
from the top down. Merging uses a temporary buffer holding the smaller
run, so extra memory is at most n/2 elements.

## Galloping mode

During a merge, if one run keeps winning (its elements are repeatedly
the smaller ones), element-by-element comparison wastes time. After a
threshold of consecutive wins (initially 7), Timsort switches to
galloping: it binary-searches in the winning run for the position where
the other run's element belongs, and copies the whole block at once.
Galloping turns merges of runs with clustered values from O(n)
comparisons into O(log n) searches per block. If galloping stops
paying off, it switches back and raises the threshold.

## Complexity and stability

- Best case O(n): already sorted or reverse-sorted input is one run.
- Worst case O(n log n): guaranteed, like merge sort, with no
  quicksort-style degenerate input.
- Space O(n) worst case for the merge buffer, often much less.
- Stable: equal elements keep their original relative order, which
  matters when sorting by successive keys.

## Where it is used

- Python's built-in `sorted` and `list.sort` (its original home).
- Java's `Arrays.sort` for object arrays and `Collections.sort`
  (primitive arrays use a dual-pivot quicksort instead, since stability
  is meaningless for primitives).
- Android, and the standard libraries of several other languages, use
  Timsort or close derivatives for their default stable sort.

## Pitfalls

- Timsort's advantage depends on existing order; on purely random data
  it is competitive but not magical, and its constant factors exceed a
  tuned quicksort's.
- The merge buffer means it is not an in-place sort; memory-constrained
  settings may prefer otherwise.
- Stability is guaranteed, but only if comparisons define a consistent
  total order; an inconsistent comparator can corrupt any sort.

## Key Takeaways

- Timsort finds natural runs, extends short ones to minrun with binary
  insertion sort, and merges under stack invariants.
- Galloping accelerates merges when one run dominates.
- It is stable, O(n) on sorted data, O(n log n) worst case, and the
  default stable sort in Python and Java objects.
