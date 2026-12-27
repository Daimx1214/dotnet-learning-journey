# Silhouette Score

The silhouette score measures how well each point fits its assigned
cluster compared with the nearest other cluster. It gives a single
number between −1 and +1 for a whole clustering, which makes it a
standard way to compare different cluster counts (for example choosing k
in k-means) when there are no ground-truth labels. Higher is better:
points are tight within their cluster and far from neighboring clusters.

## How It Works

For a point i, let a(i) be its mean distance to the other points in its
own cluster (cohesion — small is good), and b(i) be the smallest mean
distance to points of any other cluster, i.e. the nearest neighboring
cluster (separation — large is good). The silhouette of the point is
s(i) = (b(i) − a(i)) / max(a(i), b(i)). This ranges from −1 (much closer
to another cluster: probably misassigned) through 0 (on the boundary) to
+1 (well matched). The overall silhouette score is the mean of s(i) over
all points. Singleton clusters conventionally get s(i) = 0. To pick k,
run clustering for several k values and choose the one with the highest
mean silhouette, watching for a clear peak rather than tiny differences.

## Worked Example

Four points on a line in two clusters: A = {0, 2} and B = {10, 12}.

- Point 0: a = distance to 2 = 2. b = mean distance to B =
  (10 + 12)/2 = 11. s = (11 − 2)/11 = 9/11 ≈ 0.818.
- Point 2: a = 2. b = (8 + 10)/2 = 9. s = (9 − 2)/9 = 7/9 ≈ 0.778.
- Point 10: a = 2 (to 12). b = (10 + 8)/2 = 9. s ≈ 0.778.
- Point 12: a = 2. b = (12 + 10)/2 = 11. s ≈ 0.818.

Mean silhouette = (0.818 + 0.778 + 0.778 + 0.818)/4 ≈ 0.798 — a strong
clustering, as expected since the clusters are far apart relative to
their spread. If instead a point sat midway, say a = 6 and b = 6, its
silhouette would be 0, marking it as a boundary point; a negative value
would suggest it belongs to the neighboring cluster.

```csharp
// Silhouette of one point given its cluster and the other clusters (1-D).
static double Silhouette(double point, double[] own, double[][] others)
{
    double a = own.Where(p => p != point).Average(p => Math.Abs(p - point));
    double b = others.Min(c => c.Average(p => Math.Abs(p - point)));
    return (b - a) / Math.Max(a, b);
}

// Silhouette(0, new[] { 0.0, 2.0 }, new[] { new[] { 10.0, 12.0 } })
//   a = 2, b = 11, returns 9.0 / 11.0 ≈ 0.818
```

## Complexity and Pitfalls

Computing all silhouettes needs pairwise distances: O(n²) time and
memory, painful beyond tens of thousands of points (sampling is a common
fix). Pitfalls: the score favors convex, similarly sized clusters and
penalizes elongated or density-based shapes that may still be correct;
it is undefined for k = 1, so it cannot tell you "no clusters exist";
and feature scaling changes distances, hence the score — standardize
first. Treat small differences (0.51 vs 0.52) as noise, not a verdict,
and sanity-check with a plot or domain knowledge.

## Key Takeaways

- s(i) = (b − a) / max(a, b): cohesion a vs nearest-cluster distance b.
- Range −1 to +1; near +1 is well clustered, near 0 is on a boundary,
  negative suggests misassignment.
- Example: clusters {0, 2} and {10, 12} give mean silhouette ≈ 0.798.
- Use it to compare k, but it favors round, equal-sized clusters and
  costs O(n²).
