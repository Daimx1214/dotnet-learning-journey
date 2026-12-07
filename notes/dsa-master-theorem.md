# The Master Theorem

The Master Theorem solves recurrences of the form

```
T(n) = a · T(n/b) + f(n)
```

where a sub-problems of size `n/b` are solved recursively and
`f(n)` is the cost of dividing and combining. Compare `f(n)`
against `n^(log_b a)` — the cost of the leaves — and three cases
fall out.

## The Three Cases

Let `c = log_b a` (the "critical exponent").

- **Case 1 — leaves dominate:** if `f(n) = O(n^(c - ε))` for some
  `ε > 0`, then `T(n) = Θ(n^c)`. The recursion tree's leaves do
  most of the work.
- **Case 2 — balanced:** if `f(n) = Θ(n^c · log^k n)`, then
  `T(n) = Θ(n^c · log^(k+1) n)`. Every level costs about the
  same; there are `log_b n` levels.
- **Case 3 — root dominates:** if `f(n) = Ω(n^(c + ε))` *and*
  the regularity condition `a · f(n/b) ≤ k · f(n)` holds for some
  `k < 1` and large `n`, then `T(n) = Θ(f(n))`. The top level
  does most of the work, and the regularity condition guarantees
  the work shrinks geometrically down the tree.

## Worked Examples (Verified)

**Case 2 — MergeSort: `T(n) = 2T(n/2) + n`.**

`a = 2, b = 2, c = log_2 2 = 1`. `f(n) = n = Θ(n^1)`, exactly
the critical exponent, so Case 2 with `k = 0` gives
**T(n) = Θ(n log n)**. Check: the tree has `log_2 n` levels,
each doing `n` work (merge), so total `n log n`.

**Case 1 — `T(n) = 2T(n/2) + 1`.**

`a = 2, b = 2, c = 1`. `f(n) = 1 = O(n^(1 - ε))` for any
`ε < 1` (e.g. `ε = 1/2`: `1 = O(sqrt(n))`), so Case 1 gives
**T(n) = Θ(n)**. This is the recurrence of binary search tree
construction from a sorted array, or of a full binary tree with
constant work per node: the leaves dominate, and there are `n`
of them.

**Case 1, non-integer exponent — `T(n) = 3T(n/2) + n`.**

`a = 3, b = 2, c = log_2 3 ≈ 1.585`. `f(n) = n = O(n^(1.585 - ε))`
with `ε = 0.5`, so Case 1 gives **T(n) = Θ(n^log_2 3)**. The
leaves dominate even though each level does more combining work
than the last — the leaf count `n^1.585` grows faster.

**Case 3 — `T(n) = 2T(n/2) + n²`.**

`a = 2, b = 2, c = 1`. `f(n) = n² = Ω(n^(1 + ε))` with
`ε = 1`. Regularity: `a · f(n/b) = 2 · (n/2)² = n²/2 ≤ k · n²`
with `k = 1/2 < 1`. The condition holds, so Case 3 gives
**T(n) = Θ(n²)** — the root's combining work dominates.

```csharp
// Sanity check by simulation: count the work of T(n) = 2T(n/2) + n.
// Levels: log2(n), each level n work -> n * log2(n).
static long Work(int n) => n <= 1 ? 1 : 2 * Work(n / 2) + n;

// Work(8)  = 2*Work(4) + 8; Work(4) = 2*Work(2) + 4; Work(2) = 2*1 + 2 = 4.
// Work(4)  = 2*4 + 4 = 12.  Work(8) = 2*12 + 8 = 32.
// n log2 n = 8 * 3 = 24, same order as 32 (constant factors differ).
```

## When the Theorem Does Not Apply

- `a` is not constant, or `b` is not constant (e.g.
  `T(n) = T(n/2) + T(n/3) + n` — use a recursion tree instead).
- `f(n)` is not polynomially larger or smaller than `n^c`:
  `T(n) = 2T(n/2) + n log n` sits *between* cases 1 and 2 and
  the theorem stays silent (the answer is `Θ(n log² n)`, via the
  extended Case 2).
- The regularity condition fails in Case 3 — then the work does
  not shrink geometrically and no conclusion follows.

## Key Takeaways

- Compare `f(n)` with `n^(log_b a)`: leaves dominate (Case 1),
  balanced (Case 2), or root dominates (Case 3, needs the
  regularity condition).
- Verified: `T(n) = 2T(n/2) + n` → `Θ(n log n)` (MergeSort);
  `T(n) = 2T(n/2) + 1` → `Θ(n)`; `T(n) = 3T(n/2) + n` →
  `Θ(n^log_2 3)` with `log_2 3 ≈ 1.585`.
- Verified Case 3: `T(n) = 2T(n/2) + n²` → `Θ(n²)`, regularity
  holds since `2·(n/2)² = n²/2 ≤ (1/2)·n²`.
- `T(n) = 2T(n/2) + n log n` is a gap case — use the extended
  Case 2 or a recursion tree instead.
- The theorem needs constant `a` and `b` and a polynomial gap
  between `f(n)` and `n^c`.
