# Next Permutation

Given a sequence, its next permutation is the smallest arrangement of the same elements that is lexicographically greater — the successor in dictionary order. Repeatedly applying it enumerates all permutations of a multiset in sorted order, starting from the sorted arrangement, without recursion or generating duplicates when elements repeat.

## The Algorithm

Three steps, all in place:

1. Find the longest non-increasing suffix; the element just before it (the pivot) is the rightmost position that can be increased. If there is no pivot, the sequence is the last permutation — reverse it to wrap around to the first.
2. Swap the pivot with the smallest element in the suffix that is greater than the pivot (scanning from the right finds it first, since the suffix is non-increasing).
3. Reverse the suffix so it becomes the smallest possible arrangement.

This is exactly the logic behind C++ `std::next_permutation`; .NET has no built-in equivalent, so it is worth knowing by hand.

## Worked Example

Take `[1, 3, 5, 4, 2]`. Scanning from the right: `2 < 4 < 5` forms a decreasing suffix `[5, 4, 2]`, and the pivot is `3` at index 1 (since `3 < 5`). The smallest suffix element greater than `3` is `4`; swapping gives `[1, 4, 5, 3, 2]`. Reversing the suffix after the pivot gives `[1, 4, 2, 3, 5]`. Sanity check: any arrangement starting `[1, 3, ...]` is exhausted because `[5, 4, 2]` is already the largest tail, and `[1, 4, 2, 3, 5]` is the smallest arrangement starting with `[1, 4]`, so it is indeed the immediate successor. I verified this result by direct reasoning/computation.

## C# Sketch

```csharp
bool NextPermutation<T>(T[] a) where T : IComparable<T>
{
    int n = a.Length;
    int i = n - 2;
    while (i >= 0 && a[i].CompareTo(a[i + 1]) >= 0) i--;
    if (i < 0)
    {
        Array.Reverse(a);      // last permutation: wrap to first
        return false;
    }
    int j = n - 1;
    while (a[j].CompareTo(a[i]) <= 0) j--;
    (a[i], a[j]) = (a[j], a[i]);
    Array.Reverse(a, i + 1, n - i - 1);
    return true;
}

// Enumerate all distinct permutations of a multiset:
int[] a = { 1, 1, 2 };
Array.Sort(a);
do { Console.WriteLine(string.Join(",", a)); }
while (NextPermutation(a));
// prints 1,1,2 / 1,2,1 / 2,1,1 — no duplicates
```

## Complexity and Pitfalls

Each call is `O(n)` worst case but only `O(1)` amortized over a full enumeration, since most steps touch a short suffix; extra space is `O(1)`. Pitfalls: using `>=` versus `>` in the pivot scan matters with duplicates — the pivot scan must skip equal elements (`a[i] >= a[i+1]`) and the successor scan must skip elements `<=` the pivot, otherwise duplicate permutations appear or the sequence stalls. Also remember the wrap-around semantics: decide whether your caller wants `false` plus a reset to sorted order (C++ style) or an exception, and document it. For enumerating all `n!` permutations, total work is unavoidably factorial — prune with backtracking when constraints allow.

## Previous Permutation and Ranking

The mirror algorithm gives the previous permutation: find the pivot before the longest non-decreasing suffix, swap it with the largest suffix element smaller than it, and reverse the suffix. Together, next/previous let you walk permutations in either direction from any starting point, which is useful for local search over orderings. Ranking a permutation (its index in lexicographic order) and unranking (building the permutation with a given index) use factorials instead: at each position, count how many smaller unused elements could have gone there, multiplied by the factorial of the remaining positions. With duplicates, divide by the factorials of the multiplicities — or simply iterate with next-permutation when the count is small.

## Key Takeaways

- Find the pivot before the longest non-increasing suffix, swap with its successor in the suffix, reverse the suffix.
- Works in place with `O(1)` extra space and handles duplicate elements correctly.
- Starting from sorted order and iterating enumerates each distinct permutation exactly once.
- Comparison strictness (`>=` / `<=`) is the key detail for multisets.
