# Isolation Forest for Anomaly Detection

Most anomaly detectors model what normal data looks like and flag points that fit poorly. Isolation Forest flips the idea: anomalies are few and different, so they are easy to isolate. Randomly slicing the feature space separates an outlier in a handful of cuts, while a normal point buried in a dense cluster needs many cuts to isolate.

## How It Works

Build many random trees (an isolation forest). Each tree is grown on a subsample of size `psi` (256 is the common default) by repeatedly picking a random feature and a random split value between its min and max, until each point is alone in a leaf or a depth limit is hit.

For a point `x`, the path length `h(x)` is the number of edges from the root to its leaf. Averaging over all trees gives `E[h(x)]`. To turn that into a score, normalize by `c(psi)`, the average path length of an unsuccessful search in a binary search tree of `psi` points:

```text
c(n) = 2 * H(n-1) - 2 * (n-1) / n,   H(i) = sum_{j=1..i} 1/j  (harmonic number)
score s(x) = 2 ^ ( -E[h(x)] / c(psi) )
```

The score lies in (0, 1]: near 1 means isolated very quickly (anomaly), around 0.5 means a typical path length (normal), and well below 0.5 means buried deep in a dense region.

## Worked Example

First compute the normalizer for a few subsample sizes:

| n | H(n-1) | c(n) = 2H(n-1) - 2(n-1)/n |
|---|--------|---------------------------|
| 2 | 1.0000 | 1.0000 |
| 4 | 1.8333 | 2.1667 |
| 8 | 2.5929 | 3.4357 |
| 16 | 3.3182 | 4.7615 |
| 100 | 5.1774 | 8.3748 |
| 256 | 6.1204 | 10.2487 |

For example `c(4) = 2 * 1.8333 - 2 * 3/4 = 3.6667 - 1.5 = 2.1667`.

Now with the standard `psi = 256`, so `c(psi) = 10.2487`, scores for different average path lengths:

- `E[h] = 4` (isolated fast): s = 2^(-4 / 10.2487) = 2^(-0.3903) = **0.763**, a clear anomaly.
- `E[h] = 8`: s = 2^(-0.7806) = **0.582**, mildly suspicious.
- `E[h] = 10.2487` (exactly average): s = 2^(-1) = **0.500**, perfectly typical.
- `E[h] = 12` (deep in a cluster): s = 2^(-1.1709) = **0.444**, normal.

The 0.5 mark is not arbitrary: it is exactly where a point's path length equals the expected path length for ordinary data.

```csharp
double AveragePathLengthNormalizer(int n)
{
    if (n <= 1) return 0.0;
    double harmonic = 0;
    for (int i = 1; i <= n - 1; i++) harmonic += 1.0 / i;
    return 2 * harmonic - 2.0 * (n - 1) / n;
}

double AnomalyScore(double avgPathLength, int subsampleSize)
    => Math.Pow(2.0, -avgPathLength / AveragePathLengthNormalizer(subsampleSize));

// AnomalyScore(4, 256) == 0.763; AnomalyScore(12, 256) == 0.444
```

## Complexity

Training is cheap: each tree costs `O(psi log psi)` on its subsample regardless of the full dataset size, and scoring a point is `O(log psi)` per tree. Because subsampling caps the work, Isolation Forest scales to large datasets and high dimensions, and it needs no distance computations, so it avoids the curse-of-dimensionality problems of nearest-neighbor detectors. Pitfalls: axis-aligned random splits can struggle when anomalies are only visible along diagonal directions, dense clusters of anomalies can mask each other, and the contamination parameter (the fraction you flag) still has to be chosen by a human.

## Key Takeaways

- Anomalies isolate in few random cuts; normal points need many, so average path length is the signal.
- The score `2^(-E[h(x)]/c(psi))` normalizes by the expected path length `c(psi)`, with `c(256) = 10.2487`.
- Scores near 1 are anomalies, 0.5 is typical, and below 0.5 is deeply normal; `E[h] = 4` at psi 256 scores 0.763.
- Subsampling makes training and scoring fast and dimension-friendly, but the flagging threshold remains your choice.
