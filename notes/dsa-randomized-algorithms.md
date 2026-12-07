# Randomized Algorithms

Deterministic algorithms always give the same answer for the same
input. Randomized algorithms flip coins along the way, and they come
in two flavours with very different guarantees:

- **Las Vegas:** always correct, but the running time is random.
  (Randomized quicksort, randomized quickselect.)
- **Monte Carlo:** always fast, but the answer is correct only with
  some probability. (Miller-Rabin primality testing, Karger's
  min-cut.)

The trick in both cases is the same: randomness turns a bad
worst-case input into an unlikely event, and repeating the algorithm
amplifies a modest success probability into a near-certainty.

## Las Vegas vs Monte Carlo

| | Las Vegas | Monte Carlo |
| --- | --- | --- |
| Correctness | Always correct | Correct with probability `1 − ε` |
| Running time | Random (usually good in expectation) | Fixed / bounded |
| Fix a bad run | Wait — it finishes eventually | Repeat and take the majority / best answer |
| Example | Randomized quicksort | Miller-Rabin, Karger's min-cut |

A Las Vegas algorithm can be turned into a Monte Carlo one by
aborting after a time limit and reporting failure; a Monte Carlo
algorithm with a verifiable answer (e.g. a min-cut whose value can be
checked) can be repeated until a good answer appears, which makes it
effectively Las Vegas.

## Randomized Quicksort: Expected O(n log n)

Classic quicksort dies on sorted input when the pivot is always the
first element: partitions of size 0 and `n − 1` give Θ(n²)
comparisons — for n = 1,000, that is about 1,000 · 999 / 2 ≈
**499,500** comparisons. Picking the pivot uniformly at random makes
the *expected* number of comparisons about `2n ln n` — for
n = 1,000, roughly 2 · 1,000 · 6.9 ≈ **13,800**, about 36x fewer —
and, crucially, that expectation holds for *every* input, because
the randomness is in the algorithm, not the data. No adversary can
craft an input that triggers the worst case, since the pivot choices
are unknown to them.

```csharp
static void RandomizedQuickSort(int[] a, int lo, int hi)
{
    if (lo >= hi) return;
    int pivotIndex = Random.Shared.Next(lo, hi + 1); // random pivot
    (a[pivotIndex], a[hi]) = (a[hi], a[pivotIndex]);
    int p = Partition(a, lo, hi);
    RandomizedQuickSort(a, lo, p - 1);
    RandomizedQuickSort(a, p + 1, hi);
}
```

## Randomized Quickselect: Expected O(n)

Quickselect finds the k-th smallest element by partitioning like
quicksort but recursing into only one side. With a random pivot, the
expected work is a geometric series: `n + n/2 + n/4 + ... < 2n`
comparisons in expectation for the partition steps, and the standard
analysis bounds the total at roughly `4n` — linear, while a
deterministic median-of-medians selection is linear too but with a
much larger constant and far more code.

## Karger's Min-Cut: A Monte Carlo Classic

Karger's algorithm finds a minimum cut of a graph by repeatedly
picking a **random edge** and contracting its endpoints until two
vertices remain; the edges between them form a cut. The catch: it
only returns *the* minimum cut if none of the min-cut's edges was
ever contracted.

For a graph with `n` vertices and a min-cut of size `k`, the
probability that a single run survives is:

```
P(success) ≥ 2 / (n · (n − 1))
```

For n = 4 that is 2/12 = **1/6** per run — poor odds. But repeats
amplify it: after `t` independent runs, the failure probability is
at most `(1 − 2/(n(n−1)))^t ≤ e^(−2t / (n(n−1)))`. To push the
failure below 10% for n = 10, solve `e^(−2t/90) ≤ 0.1`, giving
`t ≥ (90/2) · ln 10 ≈ 45 · 2.303 ≈ 104` runs. The textbook bound
repeats `n² ln n / 2` times (about 115 runs for n = 10) to drive the
failure probability below `1/n`. Each run costs O(n²), so the whole
thing is O(n⁴ log n) — polynomial, simple, and the first proof that
min-cut had a randomized polynomial algorithm.

## When Randomness Helps — and When It Does Not

- **Helps:** breaking symmetry (random pivots), avoiding adversarial
  worst cases, sampling and estimation (Monte Carlo integration,
  randomized hashing), and problems where a random construction is
  easy but a deterministic one is hard (Karger).
- **Does not help:** when the answer must be *provably* correct and
  cannot be verified (a wrong Monte Carlo answer is silent), when
  the input distribution is already benign, or when a deterministic
  algorithm with the same bound exists and is simple (use it).
- **Mind the seed:** `Random.Shared` is fine for algorithms, but
  never use it for cryptography — use
  `RandomNumberGenerator` there. And a fixed seed makes runs
  reproducible, which is useful for debugging flaky randomized code.

## Key Takeaways

- Las Vegas = always correct, random running time (randomized
  quicksort); Monte Carlo = fixed time, probably correct (Karger,
  Miller-Rabin).
- Randomized quicksort: expected ~2n ln n comparisons (~13,800 for
  n = 1,000) vs ~499,500 worst case for a fixed pivot on sorted
  input.
- Randomized quickselect runs in expected O(n) — roughly 4n
  comparisons — versus quicksort's O(n log n).
- Karger's min-cut succeeds with probability at least 2/(n(n−1))
  per run (1/6 for n = 4); about 104 repeats push the failure
  below 10% for n = 10.
- Repeat to amplify: independent runs multiply failure
  probabilities, so a mediocre per-run chance becomes a near
  certainty cheaply.
