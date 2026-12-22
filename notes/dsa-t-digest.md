# T-Digests: Accurate Percentiles from a Stream

A t-digest is a compact summary of a stream of numbers that answers quantile questions — "what is
the p50, p95, p99 latency?" — with accuracy that is best exactly where it matters most: at the
tails. It was designed by Ted Dunning for monitoring systems, where you cannot store every
measurement but still need to know whether p99.9 latency doubled. A digest of a few hundred
centroids can summarise millions of values, and digests from many servers merge into one.

## Centroids and the scale function

The digest stores a sorted list of **centroids**, each a pair `(mean, count)` summarising a
cluster of nearby values. Adding a value creates a tiny centroid and periodically merges
neighbours, but merging is governed by a **scale function** that limits how much weight a centroid
near quantile `q` may hold:

```text
maxWeight(q) ≈ 4 * N * q * (1 - q) / delta
```

Here `N` is the total number of values seen and `delta` (often 100) is a compression parameter:
larger delta, more centroids, more accuracy. The `q * (1 - q)` term is the whole trick — it is
largest at the median and shrinks toward the extremes, so centroids near the tails are forced to
stay small and therefore precise, while the middle is summarised coarsely.

## Worked example: where the accuracy goes

Take `N = 10,000` values and `delta = 100`, and apply the weight limit:

- At the median, q = 0.5: max weight = 4 x 10000 x 0.25 / 100 = **100**. One centroid may summarise 100 values around the median.
- At q = 0.99: max weight = 4 x 10000 x 0.0099 / 100 = **3.96**, so a centroid near p99 holds at most about 4 values.
- At q = 0.999: max weight = 4 x 10000 x 0.000999 / 100 ≈ **0.4**, less than one value — extreme-tail values effectively get their own centroids, so p99.9 is estimated from near-exact data.

That gradient is why t-digests report p99 with far smaller relative error than fixed-bucket
histograms of the same size, which spread their resolution evenly.

To estimate a quantile from centroids, walk the sorted list accumulating counts until you pass the
target rank, then interpolate between neighbouring centroid centres. Suppose a digest of 100
values has centroids `(10, 40)`, `(20, 40)`, `(30, 20)`. Their centres sit at cumulative fractions
0.2, 0.6, and 0.9 (half of each centroid's own count, plus everything before it, over 100).
Estimating the median q = 0.5 by linear interpolation between the first two centres: 10 + (0.5 -
0.2) / (0.6 - 0.2) x 10 = **17.5**. The p95 estimate falls beyond the last centre, so it is
clamped toward the final centroid's mean, 30 — a reminder that the very extremes are bounded by
the largest values actually seen.

Merging two digests is just as simple: concatenate their centroid lists, sort by mean, and re-
apply the merging rule with the combined `N`. This is what makes the structure practical for
distributed monitoring — each host keeps a digest, and a collector merges them into a fleet-wide
p99 without moving raw data.

## A minimal C# sketch

```csharp
public sealed class TDigest {
    private readonly double _delta; private long _total;
    private readonly List<(double Mean, long Count)> _centroids = new();
    public TDigest(double delta = 100) => _delta = delta;
    public void Add(double value) {
        _centroids.Add((value, 1)); _total++;
        if (_centroids.Count > 10 * _delta) Compress();
    }
    private double MaxWeight(double q) => 4.0 * _total * q * (1.0 - q) / _delta;
    private void Compress() {
        _centroids.Sort((a, b) => a.Mean.CompareTo(b.Mean));
        var merged = new List<(double, long)>();
        long seen = 0;
        foreach ((double mean, long count) in _centroids) {
            if (merged.Count > 0) {
                (double m, long c) = merged[^1];
                double q = (seen - c / 2.0) / _total; // centre of last centroid
                if (c + count <= MaxWeight(q)) {
                    merged[^1] = ((m * c + mean * count) / (c + count), c + count);
                    seen += count; continue;
                }
            }
            merged.Add((mean, count));
            seen += count;
        }
        _centroids.Clear(); _centroids.AddRange(merged);
    }
    public double Quantile(double q) {
        Compress();
        double target = q * _total; long seen = 0;
        foreach ((double mean, long count) in _centroids) {
            if (seen + count >= target) return mean; // simplified: no interpolation
            seen += count;
        }
        return _centroids[^1].Mean;
    }
}
```

## Complexity, use cases, and pitfalls

Memory is O(delta) centroids regardless of stream length; adding a value is amortised near O(1)
with periodic compression, and a quantile query is O(delta). Typical uses are latency percentiles
in metrics pipelines, where the alternative — shipping every sample to a central store — is too
expensive, and pre-aggregating into fixed histogram buckets destroys tail accuracy.


- A t-digest is an approximation with no hard error bound for arbitrary data; adversarial or heavily multimodal distributions can mislead it. Validate against exact quantiles on representative data before trusting p99.9 alerts.
- Digests only merge cleanly if they summarise disjoint data. Merging overlapping windows double-counts values, and there is no way to subtract a digest back out, which complicates sliding-window percentiles.
- The minimum and maximum are exact only if the implementation tracks them separately; centroid means at the edges are averages, not extremes.
- For exact answers over stored data, sort and index. Reach for a t-digest when the stream is unbounded or spread across many machines.

## Key Takeaways

- A t-digest summarises a stream as a few hundred `(mean, count)` centroids, independent of how many values were added.
- The scale function caps centroid weight near quantile q at about 4Nq(1-q)/delta, forcing tiny, precise centroids at the tails.
- With N = 10,000 and delta = 100, a median centroid may hold 100 values but a p99 centroid only about 4 — accuracy lands where percentiles matter.
- Digests merge by concatenating and re-compressing centroids, suiting distributed latency monitoring; they cannot be subtracted or un-merged.
