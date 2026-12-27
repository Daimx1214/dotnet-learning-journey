# Hierarchical Clustering (Agglomerative)

Agglomerative hierarchical clustering builds a tree of clusters bottom-up:
start with every point as its own cluster, repeatedly merge the two
closest clusters, and continue until one cluster remains. The result is a
dendrogram — a tree diagram whose merge heights show how dissimilar the
merged groups were — and cutting the tree at any height gives a flat
clustering with that many groups. Unlike k-means, you do not choose the
number of clusters up front.

## How It Works

"Closest" between clusters is defined by a **linkage** criterion.
**Single linkage** uses the minimum distance between any pair of points
across the two clusters; it can chain elongated shapes together.
**Complete linkage** uses the maximum pair distance, favoring compact
clusters. **Average linkage** uses the mean of all cross-pair distances.
**Ward linkage** merges the pair that increases total within-cluster
variance the least, and usually gives balanced, spherical clusters
similar to k-means. The algorithm needs a distance matrix between points
(Euclidean by default, but any metric works), then merges greedily —
merges are never undone, which is both its simplicity and its weakness.

## Worked Example

Four points on a line: 0, 2, 5, 9. Pairwise distances: 0–2 = 2, 0–5 = 5,
0–9 = 9, 2–5 = 3, 2–9 = 7, 5–9 = 4.

- Step 1: the closest pair is {0} and {2} at distance 2 — merge into
  {0, 2}.
- Step 2: distances from {0, 2} to {5} depend on linkage: single =
  min(5, 3) = 3; complete = max(5, 3) = 5; average = (5 + 3)/2 = 4.
  Distance {5}–{9} is 4. So single linkage merges {0, 2} with {5} next
  (3 < 4), average linkage ties at 4, and complete linkage merges {5}
  with {9} first (4 < 5).
- Step 3 (single linkage): {0, 2, 5} to {9} is min(9, 7, 4) = 4, the
  final merge.

Cutting the single-linkage dendrogram between heights 2 and 3 gives
clusters {0, 2}, {5}, {9}; cutting between 3 and 4 gives {0, 2, 5}, {9}.
Same data, different linkage, different tree — linkage choice is a real
modeling decision.

```csharp
// Average-linkage distance between two clusters of 1-D points.
static double AverageLinkage(double[] a, double[] b)
{
    double sum = 0;
    foreach (double x in a)
        foreach (double y in b)
            sum += Math.Abs(x - y);
    return sum / (a.Length * b.Length);
}

// AverageLinkage(new[] { 0.0, 2.0 }, new[] { 5.0 }) -> (5 + 3) / 2 = 4.0
// Single linkage would take the Min instead, complete the Max.
```

## Complexity and Pitfalls

Naive agglomerative clustering is O(n³) time and O(n²) memory for the
distance matrix, so it suits hundreds to a few thousand points, not
millions. Pitfalls: single linkage's chaining, where a trail of points
bridges two real clusters; sensitivity to feature scaling, since
distances dominate everything — standardize features first; outliers,
which merge last and distort dendrogram heights; and greedy merges that
cannot be corrected later. Always inspect the dendrogram for a natural
cut height rather than picking the cluster count blindly.

## Key Takeaways

- Bottom-up merging of closest clusters; the dendrogram records merges.
- Linkage defines cluster distance: single = min, complete = max,
  average = mean, Ward = least variance increase.
- Example: {0, 2} to {5} is 3 (single), 5 (complete), 4 (average) —
  enough to change the merge order.
- O(n²) memory limits it to modest datasets; scale features first.
