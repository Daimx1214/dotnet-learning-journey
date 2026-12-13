# Reservoir Sampling (Algorithm R)

Reservoir sampling picks a uniform random sample of `k` items from a
stream whose length is unknown in advance — possibly too large to store —
in a single pass and `O(k)` memory.

## The Algorithm

Fill the reservoir with the first `k` items. For the `i`-th item after
that (i > k), pick a random integer `j` in `[1, i]`; if `j <= k`, replace
reservoir slot `j` with the new item, otherwise discard it.

```csharp
static List<T> ReservoirSample<T>(IEnumerable<T> stream, int k, Random rng)
{
    var reservoir = new List<T>(k);
    var i = 0;
    foreach (var item in stream)
    {
        i++;
        if (reservoir.Count < k)
        {
            reservoir.Add(item);
        }
        else
        {
            var j = rng.Next(1, i + 1);   // uniform in [1, i]
            if (j <= k)
                reservoir[j - 1] = item;
        }
    }
    return reservoir;
}
```

Each item is examined once: `O(n)` time, `O(k)` space. If the stream has
fewer than `k` items, the reservoir simply contains all of them.

## Why It Is Uniform

Claim: after processing `i` items, each of them is in the reservoir with
probability `k / i`.

Induction: true at `i = k` (probability 1 = k/k). Assume true after `i`
items and item `i + 1` arrives. The new item enters with probability
`k / (i + 1)` by construction. An old item survives if it was present
(probability `k / i`) and is not the slot replaced: replacement happens
with probability `k / (i + 1)`, and given replacement, a specific slot is
chosen with probability `1 / k`, so survival probability is
`1 - 1 / (i + 1) = i / (i + 1)`. Total: `(k / i) * (i / (i + 1)) =
k / (i + 1)`. So after the full stream of length `n`, every item is kept
with probability exactly `k / n` — a uniform sample.

## Worked Trace

`k = 3`, stream `10, 20, 30, 40, 50`:

```text
i=1..3: reservoir = [10, 20, 30]
i=4 (40): j = 2 (<= 3)  -> replace slot 2 -> [10, 40, 30]
i=5 (50): j = 5 (> 3)   -> discard        -> [10, 40, 30]
```

Item 40 entered with probability 3/4; item 50 with probability 3/5. The
final sample `[10, 40, 30]` is one of the equally likely 3-subsets.

## When to Use It

- Sampling logs, events, or sensor data too large to hold or of unknown
  length.
- One-pass analytics where a second pass is impossible.
- Weighted variants (Algorithm A-ES) exist when items have weights; plain
  Algorithm R assumes uniform sampling.

## Pitfalls

- Using `rng.Next(1, i)` instead of `rng.Next(1, i + 1)` excludes `i`,
  biasing against later items — check the inclusive bound.
- Seeding `Random` per item destroys uniformity; create one instance.
- Reservoir sampling gives a uniform subset, but the order inside the
  reservoir is not a uniform shuffle of the sample.

## Key Takeaways

- Fill with the first `k` items; item `i > k` replaces a random slot with
  probability `k / i`.
- Induction shows every item ends up sampled with probability `k / n`.
- Single pass, `O(n)` time, `O(k)` memory, unknown stream length is fine.
- Off-by-one in the random range is the classic way to bias it.
