# DBSCAN Clustering

DBSCAN (Density-Based Spatial Clustering of Applications with Noise)
groups points that are packed closely together and labels isolated points
as noise. Unlike k-means it does not need the number of clusters in
advance, it can find clusters of any shape (rings, crescents, chains), and
it refuses to force outliers into a cluster. It is a standard tool for
geospatial data, anomaly detection, and anywhere "dense region" is the
natural definition of a group.

## How It Works

DBSCAN has two parameters: eps, a neighborhood radius, and minPts, the
minimum number of points (counting the point itself, in the convention
used here) that must lie within eps for a point to be a core point. A
non-core point within eps of a core point is a border point and joins
that core point's cluster. A point that is neither core nor reachable from
a core point is noise. Clusters grow by chaining: starting from a core
point, every density-reachable point — reached by hopping between core
points whose eps-neighborhoods overlap — joins the same cluster. Because
growth follows density rather than distance to a center, cluster shapes
can be arbitrary.

## Worked Example

Nine points, eps = 0.5, minPts = 3 (counting the point itself):

(1, 1), (1.2, 1.1), (0.9, 1.3), (1.1, 0.8),
(5, 5), (5.2, 5.1), (4.9, 5.3), (5.1, 4.8), and (3, 3).

Neighborhood counts within eps = 0.5:

- (1, 1): 4 neighbors — itself plus (1.2, 1.1) at 0.2236, (0.9, 1.3) at
  0.3162, (1.1, 0.8) at 0.2236 → core
- (1.2, 1.1): 4 neighbors → core
- (0.9, 1.3): 3 neighbors (itself, (1, 1), (1.2, 1.1); note (1.1, 0.8) is
  0.5385 away, just outside eps) → core
- (1.1, 0.8): 3 neighbors → core
- (5, 5): 4 neighbors → core; (5.2, 5.1): 4 → core
- (4.9, 5.3): 3 neighbors → core; (5.1, 4.8): 3 → core
- (3, 3): 1 neighbor (only itself; the nearest other point is about
  2.6173 away) → not core, and not within eps of any core point → noise

So the first four points form cluster A, the next four form cluster B,
and (3, 3) is noise. This dataset happens to have no border points —
every clustered point is core — but with a sparser fringe, border points
would attach to whichever cluster reaches them first.

```csharp
// Core-point test: at least minPts points within eps (including itself).
static bool IsCore((double X, double Y) p, List<(double X, double Y)> points,
                   double eps, int minPts)
{
    int count = 0;
    foreach (var q in points)
    {
        double dx = p.X - q.X, dy = p.Y - q.Y;
        if (dx * dx + dy * dy <= eps * eps && ++count >= minPts)
            return true;
    }
    return false;
}
// Full DBSCAN: BFS/DFS from each unvisited core point over
// eps-neighborhoods, labeling reached points with the cluster id;
// points never reached stay noise (-1).
```

## Complexity and Pitfalls

A naive implementation is O(n²) distance checks; with a spatial index
(kd-tree, grid) it drops toward O(n log n) in low dimensions. Pitfalls:
eps and minPts are sensitive — too small an eps shatters clusters into
noise, too large merges everything; a single global eps fails when
clusters have very different densities (that is what HDBSCAN addresses);
features must be scaled first, since eps is a raw distance; and border
points reachable from two clusters get assigned by visit order, so their
label is not canonical.

## Key Takeaways

- Core points have at least minPts points within eps; clusters chain
  through overlapping core neighborhoods; the rest is border or noise.
- With eps = 0.5 and minPts = 3, the example gives two 4-point clusters
  and labels (3, 3) as noise — no k needed, outliers excluded.
- Cluster shape is unrestricted, but one global density threshold is the
  main limitation.
- Scale features before choosing eps, and expect O(n²) without an index.
