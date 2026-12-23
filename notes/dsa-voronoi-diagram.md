# Voronoi Diagram

Given a set of sites (points) in the plane, the Voronoi diagram partitions the
plane into cells, one per site, where each cell contains exactly the points
closer to that site than to any other. Cell boundaries are pieces of
perpendicular bisectors between pairs of sites, and cell vertices are points
equidistant from three or more sites. Voronoi diagrams model nearest-facility
regions, and they are the dual of the Delaunay triangulation: two sites share a
Voronoi edge exactly when they are connected in the Delaunay triangulation.

## Structure and Construction

Each cell is a convex polygon (possibly unbounded for sites on the convex
hull), since it is an intersection of half-planes, one per rival site. That
observation gives a simple construction: for each site, clip a large bounding
box against the bisector half-plane of every other site. That is O(n^2)
clipping operations overall, fine for hundreds of sites. Fortune's sweep-line
algorithm builds the whole diagram in O(n log n), but it is notoriously fiddly
to implement correctly.

Nearest-site queries are the common use: with the diagram built, a point
location structure finds the containing cell in O(log n). For a handful of
sites, just scanning all distances is simpler and often faster in practice.

## Worked Example

Take sites A = (0, 0), B = (4, 0), and C = (0, 3). The bisector of A and B is
the vertical line x = 2, and the bisector of A and C is y = 1.5. These meet at
(2, 1.5), which is at distance 2.5 from A, and indeed also 2.5 from B and from
C: it is the circumcenter of triangle ABC, and the single Voronoi vertex where
all three cells meet. The third bisector, between B and C, also passes through
(2, 1.5), as it must.

For a query point Q = (3, 2), distances are: to A, sqrt(13) ≈ 3.606; to B,
sqrt(5) ≈ 2.236; to C, sqrt(10) ≈ 3.162. So Q lies in B's cell, consistent
with Q being right of x = 2 and on B's side of the B-C bisector.

```csharp
// Nearest site by brute force; compare squared distances to skip sqrt.
static int NearestSite(List<(double X, double Y)> sites, double qx, double qy)
{
    int best = -1;
    double bestDistSq = double.MaxValue;
    for (int i = 0; i < sites.Count; i++)
    {
        double dx = sites[i].X - qx, dy = sites[i].Y - qy;
        double distSq = dx * dx + dy * dy;
        if (distSq < bestDistSq)
        {
            bestDistSq = distSq;
            best = i;
        }
    }
    return best;
}

// Sites (0,0), (4,0), (0,3); query (3,2) returns index 1 (site B).
```

## Complexity and Pitfalls

Building all cells by half-plane clipping is O(n^2) clips; Fortune's algorithm
is O(n log n) but complex. Degenerate cases cause most bugs: four cocircular
sites make a vertex where four cells meet, collinear sites produce parallel
bisectors and strip-like cells, and duplicate sites have no well-defined cells
at all. Decide a tie-breaking rule for points exactly on a bisector. Finally,
remember cells of hull sites are unbounded, so any polygon representation
needs an artificial bounding box, and results near the box edge should not be
over-interpreted.

## Key Takeaways

- Each Voronoi cell is the set of points nearest to one site, and is a convex
  polygon cut out by bisector half-planes.
- Vertices are circumcenters of site triples; for (0,0), (4,0), (0,3) the
  vertex is (2, 1.5) at distance 2.5 from all three.
- Clipping construction is O(n^2); Fortune's sweep line is O(n log n).
- Handle cocircular, collinear, and duplicate sites deliberately.
