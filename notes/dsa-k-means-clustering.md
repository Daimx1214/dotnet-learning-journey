# K-Means Clustering

K-means partitions n points into k clusters so that points sit close to their
cluster's center. Closeness is measured by the sum of squared Euclidean
distances to the assigned centroid (the SSE, or inertia). Lloyd's algorithm
alternates two steps: assign each point to its nearest centroid, then move
each centroid to the mean of its assigned points. Each step can only decrease
the SSE, so the process converges, though possibly to a local optimum rather
than the global one.

## The Algorithm

Initialize k centroids, commonly with k-means++ seeding, which picks the first
centroid at random and each next one with probability proportional to its
squared distance from the nearest already-chosen centroid. This spreads the
seeds out and greatly improves results over uniform random starts. Then repeat
assign-and-update until assignments stop changing or a maximum iteration count
is reached. Running the whole procedure several times and keeping the lowest
SSE is standard practice.

## Worked Example

Take six points: (0,0), (0,2), (1,1), (10,0), (10,2), (9,1), with k = 2 and
initial centroids (0,1) and (10,1). Assignment puts the first three points in
cluster 1 and the last three in cluster 2, since each group is clearly nearer
its own seed. Updating gives new centroids at the group means:
((0+0+1)/3, 1) = (1/3, 1) ≈ (0.333, 1) and ((10+10+9)/3, 1) = (29/3, 1)
≈ (9.667, 1). Reassigning changes nothing, so the algorithm has converged.

The final SSE: cluster 1 contributes (1/3)^2+1 for (0,0), the same for (0,2),
and (2/3)^2 for (1,1), totalling 8/3. Cluster 2 is symmetric and also gives
8/3, so total SSE = 16/3 ≈ 5.333.

```csharp
static (double X, double Y)[] KMeans(
    (double X, double Y)[] points, (double X, double Y)[] centroids, int iters)
{
    int k = centroids.Length;
    var assign = new int[points.Length];
    for (int iter = 0; iter < iters; iter++)
    {
        for (int i = 0; i < points.Length; i++) // assign
        {
            double best = double.MaxValue;
            for (int c = 0; c < k; c++)
            {
                double dx = points[i].X - centroids[c].X;
                double dy = points[i].Y - centroids[c].Y;
                double d = dx * dx + dy * dy;
                if (d < best) { best = d; assign[i] = c; }
            }
        }
        var sumX = new double[k]; var sumY = new double[k]; var count = new int[k];
        for (int i = 0; i < points.Length; i++) // accumulate
        {
            sumX[assign[i]] += points[i].X;
            sumY[assign[i]] += points[i].Y;
            count[assign[i]]++;
        }
        for (int c = 0; c < k; c++) // update, keep old centroid if empty
            if (count[c] > 0)
                centroids[c] = (sumX[c] / count[c], sumY[c] / count[c]);
    }
    return centroids;
}
```

## Complexity and Pitfalls

Each iteration costs O(n k d) for n points in d dimensions, and the iteration
count is usually small in practice. Pitfalls: results depend on initialization,
so use k-means++ and multiple restarts; features on different scales dominate
the distance, so standardize first; empty clusters need a policy (keep the old
centroid or reseed at a far point); and k-means assumes roughly spherical,
similarly sized clusters, so elongated or nested shapes are split badly. The
choice of k itself is external, often guided by the elbow method or silhouette
score.

## Key Takeaways

- Lloyd's algorithm alternates nearest-centroid assignment with mean updates,
  monotonically decreasing SSE.
- Six points in two obvious groups converge to centroids (1/3, 1) and
  (29/3, 1) with SSE 16/3 ≈ 5.333.
- Per-iteration cost is O(n k d); convergence is to a local optimum.
- Use k-means++ seeding, restarts, and feature scaling for reliable results.
