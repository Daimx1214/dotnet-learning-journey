# Meet-in-the-Middle

Brute force over all `2^n` subsets dies around n = 30. **Meet-in-the-middle**
splits the input into two halves of n/2, enumerates all `2^(n/2)` subsets
of each half, and combines the halves cleverly — usually by sorting one
half and binary-searching it. The cost drops from `2^n` to about
`2^(n/2) · log`, which is the difference between impossible and instant
for n = 40.

## The Pattern: Split, Enumerate, Combine

1. **Split** the array into two halves, `L` and `R`, each of size ~n/2.
2. **Enumerate** all subset sums (or subset states) of each half:
   `2^(n/2)` values per half.
3. **Combine:** for each value `x` in the left list, look for
   `target - x` in the right list. Sort the right list once and use
   binary search, or use a frequency map.

```csharp
// Count subsets of nums that sum to target.
long CountSubsets(int[] nums, int target)
{
    int n = nums.Length, mid = n / 2;
    var left  = SubsetSums(nums[..mid]);   // 2^(n/2) values
    var right = SubsetSums(nums[mid..]);   // 2^(n/2) values
    right.Sort();

    long count = 0;
    foreach (long x in left)
    {
        // How many right-half sums equal target - x?
        int lo = LowerBound(right, target - x);
        int hi = UpperBound(right, target - x);
        count += hi - lo;
    }
    return count;
}

List<long> SubsetSums(int[] a)
{
    var sums = new List<long> { 0 };
    foreach (int v in a)
    {
        int m = sums.Count;
        for (int i = 0; i < m; i++) sums.Add(sums[i] + v);
    }
    return sums;
}
```

Every subset of the whole array is a left subset plus a right subset,
so counting pairs `(x, target - x)` counts every subset exactly once.
Sorting the right half costs `2^(n/2) · log(2^(n/2))`, and each of the
`2^(n/2)` left values costs one binary search — total
`O(2^(n/2) · n)`.

## Why Not Just Brute Force?

| n | Brute force `2^n` | Meet-in-the-middle `2^(n/2)` |
|---|-------------------|-------------------------------|
| 20 | ~1 million | ~1 thousand |
| 30 | ~1 billion | ~33 thousand |
| 40 | ~1 trillion | ~1 million |
| 50 | ~1 quadrillion | ~34 million |

At n = 40, brute force is hopeless and meet-in-the-middle finishes in
well under a second. The price is memory: both halves' lists must be
held at once, `2 · 2^(n/2)` numbers — about 16 MB for n = 40 with
8-byte values.

## Variations of the Combine Step

- **Counting** (above): sort one half, binary-search the complement,
  use `LowerBound`/`UpperBound` to count duplicates.
- **Existence:** same, but stop at the first hit — or use a `HashSet`
  for the right half and test membership in O(1).
- **Closest to target:** for each left value, binary-search the nearest
  right value to `target - x` and keep the best pair.
- **Maximum sum ≤ target:** same nearest-search, keeping the largest
  feasible total.
- **Two-pointer merge:** when both halves are sorted, a two-pointer
  scan can replace the per-element binary search.

The same split also works beyond subset sums: split a string problem
into halves, a knapsack into halves, or a Hamiltonian path into halves.
The pattern is always "enumerate half, combine with a lookup".

## Worked Example: Subset Sums of [3, 34, 4, 12, 5, 2]

Split into `L = [3, 34, 4]` and `R = [12, 5, 2]`. All subset sums:

| Half | Subset sums |
|------|-------------|
| L | 0, 3, 34, 37, 4, 7, 38, 41 |
| R | 0, 12, 5, 17, 2, 14, 7, 19 |

**Target 9.** For each left sum `x`, need `9 - x` in R:

- `x = 4` → need 5: present (`{5}`) → subset `{4, 5}`.
- `x = 7` → need 2: present (`{2}`) → subset `{3, 4, 2}`.
- All other `x` values need a sum R does not contain (e.g. `x = 0`
  needs 9, `x = 3` needs 6).

**Exactly 2 subsets: `{4, 5}` and `{3, 4, 2}`** — confirmed by
enumerating all 64 subsets of the full array.

**Target 14.** `x = 0` needs 14 (`{12, 2}`) and `x = 12`... no —
`x` comes from L: `x = 0` needs 14 → subset `{12, 2}`; `x = 7`
needs 7 → subset `{3, 4, 5, 2}`. **Exactly 2 subsets.**

**Target 0.** Only the empty subset: `x = 0` needs 0. **Exactly 1.**

Notice the trap: the halves share the value 7 (L has `{3, 4}`, R has
`{5, 2}`), so counting duplicates correctly — `UpperBound - LowerBound`
rather than a single binary search — is essential.

## Complexity and Limits

- Time: `O(2^(n/2) · n)` with sorting + binary search, or
  `O(2^(n/2))` average with a hash map for the right half.
- Memory: `O(2^(n/2))` to hold both lists.
- Practical limit: n ≈ 40–45 with plain enumeration. Beyond that the
  halves themselves explode, and you need a different idea (DP on the
  sum, if the sum is small, or a smarter algorithm for the problem).
- If the target sum is small (say ≤ 10^5), plain DP over sums —
  `O(n · target)` — is simpler and faster. Meet-in-the-middle wins
  when the numbers are large and only n is small.

## Key Takeaways

- Split n into two halves, enumerate all `2^(n/2)` subset states of
  each, then combine with a sort + binary search (or a hash map).
- Counting pairs `(x, target - x)` counts every subset exactly once;
  use `UpperBound - LowerBound` so duplicate sums are counted.
- Cost drops from `2^n` to about `2^(n/2)`: n = 40 goes from a trillion
  operations to about a million.
- For `[3, 34, 4, 12, 5, 2]`: target 9 → **2** subsets, target 14 → **2**,
  target 0 → **1** — all verified by full enumeration of the 64 subsets.
- Use meet-in-the-middle when n is ~30–45 and the values are too large
  for sum-DP; use sum-DP when the target sum itself is small.
- The same split-enumerate-combine shape applies to knapsack, closest
  sum, and other half-decomposable problems.
