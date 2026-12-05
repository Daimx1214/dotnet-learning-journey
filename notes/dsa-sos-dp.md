# Sum Over Subsets DP (SOS DP)

Given an array `f` indexed by bitmask, **SOS DP** computes for every
mask the sum of `f[sub]` over all submasks `sub ⊆ mask` — or, with one
sign change, over all supermasks. It does in `O(n · 2^n)` what the naive
"iterate all submasks of each mask" does in `O(3^n)`, and it is the
standard tool for counting problems over subsets.

## The Problem

`f[mask]` is defined for all `2^n` masks. We want:

```text
g[mask] = sum of f[sub] for all sub ⊆ mask      (subset sums)
h[mask] = sum of f[sup] for all sup ⊇ mask      (superset sums)
```

Naively, mask `m` has `2^popcount(m)` submasks, and summing over all
masks gives `Σ C(n,k) · 2^k = 3^n` operations. For n = 20 that is
3.5 billion — too slow. SOS DP restructures the work into n passes of
`2^n` steps each.

## The Zeta Transform

The subset-sum version is called the **zeta transform**. The idea: in
pass `i`, add to every mask that contains bit `i` the value of the same
mask with bit `i` removed. After processing all n bits, each mask has
accumulated exactly its submasks.

```csharp
// f has length 1 << n. After this, f[mask] = sum of original f[sub]
// over all sub ⊆ mask.
void ZetaTransform(long[] f, int n)
{
    for (int i = 0; i < n; i++)
        for (int mask = 0; mask < (1 << n); mask++)
            if ((mask & (1 << i)) != 0)
                f[mask] += f[mask ^ (1 << i)];
}
```

Why it works: after pass `i`, `f[mask]` is the sum over submasks of
`mask` that may differ from `mask` only in bits `0..i`. Each pass lets
one more bit vary, so after all n passes every submask is included
exactly once. The inner `if` skips masks without bit `i`, so each pass
touches `2^(n-1)` masks: total `O(n · 2^n)`.

The **superset** version is the mirror image — iterate masks that do
*not* contain bit `i` and add the value with the bit set:

```csharp
// After this, f[mask] = sum of original f[sup] over all sup ⊇ mask.
void ZetaTransformSuperset(long[] f, int n)
{
    for (int i = 0; i < n; i++)
        for (int mask = 0; mask < (1 << n); mask++)
            if ((mask & (1 << i)) == 0)
                f[mask] += f[mask | (1 << i)];
}
```

Both transforms are invertible (the **Möbius transform**): replace
`+=` with `-=` and run the same loops, and you recover the original
`f`. That inversion is what makes SOS DP useful for inclusion-exclusion
style counting.

## Where It Is Used

- **Counting subsets with a property:** let `f[mask] = 1` if the set
  `mask` is "good" (e.g. an independent set, a clique, a valid
  assignment). Then `g[mask]` counts good subsets of `mask`.
- **Frequency of submasks:** given many sets, `f[mask]` = how many input
  sets equal `mask`; `g[mask]` = how many input sets are subsets of
  `mask`. A classic query: "how many of my sets fit inside this one?"
- **AND/OR convolution:** counting pairs `(a, b)` with `a & b == 0`,
  or with `a | b == full`, reduces to a zeta transform, a pointwise
  product, and a Möbius transform — `O(n · 2^n)` instead of `O(4^n)`.
- **DP over subsets with "for all submasks" transitions**, where the
  naive transition would iterate all `2^popcount` submasks per state.

The constraint is the same as bitmask DP: n must be at most ~20–22,
because the array itself has `2^n` entries.

## Worked Example: n = 3

Take `f = [5, 1, 4, 2, 3, 0, 6, 7]`, indexed by mask in binary
(`f[0b101] = f[5] = 0`). Run the zeta transform, one bit at a time:

| Step | Array (masks 0–7) |
|------|-------------------|
| Start | 5, 1, 4, 2, 3, 0, 6, 7 |
| After bit 0 | 5, **6**, 4, **6**, 3, **3**, 6, **13** |
| After bit 1 | 5, 6, **9**, **12**, 3, 3, **9**, **16** |
| After bit 2 | 5, 6, 9, 12, **8**, **9**, **18**, **28** |

Check two entries by hand. `g[5]`, mask `0b101`, has submasks
`{000, 001, 100, 101}` = `f[0] + f[1] + f[4] + f[5]` =
5 + 1 + 3 + 0 = **9** ✓. `g[7]`, mask `0b111`, sums all of `f`:
5 + 1 + 4 + 2 + 3 + 0 + 6 + 7 = **28** ✓.

The superset sums for the same `f` are `h = [28, 10, 19, 9, 16, 7, 13, 7]`.
Check `h[2]`, mask `0b010`: supermasks are `010, 011, 110, 111`,
so `f[2] + f[3] + f[6] + f[7]` = 4 + 2 + 6 + 7 = **19** ✓. And
`h[0] = 28` (every mask is a supermask of the empty set) while
`g[0] = 5` (only `f[0]` itself).

## Complexity and Limits

- Time `O(n · 2^n)`, memory `O(2^n)` — the array itself is the limit.
- n = 20 → ~20 million operations, fine. n = 25 → ~800 million,
  borderline. n = 30 → the array alone is 8 GB of `long`s: impossible.
- The naive per-mask submask enumeration is `O(3^n)` — SOS DP is what
  makes n = 20 feasible at all.
- Watch out for overflow: sums over `2^n` terms can exceed 32-bit
  range even when every `f` value is small — use `long` (or take the
  sum modulo `MOD` when the problem asks for it).

## Key Takeaways

- SOS DP (zeta transform) computes all subset sums — or all superset
  sums — in `O(n · 2^n)` instead of the naive `O(3^n)`.
- Each pass `i` adds `f[mask ^ (1 << i)]` into every mask containing
  bit `i`; after n passes every submask has been included exactly once.
- The transform inverts by changing `+=` to `-=` (Möbius transform),
  which powers AND/OR convolution and inclusion-exclusion counting.
- For `f = [5, 1, 4, 2, 3, 0, 6, 7]` (n = 3), subset sums are
  `[5, 6, 9, 12, 8, 9, 18, 28]` and superset sums are
  `[28, 10, 19, 9, 16, 7, 13, 7]` — both hand-verified.
- Typical uses: counting good subsets, "how many input sets fit inside
  this mask", and AND/OR convolution.
- Practical limit is n ≈ 20–22, set by the `2^n`-sized array; use
  `long` for the sums.
