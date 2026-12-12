# Quadtrees

A quadtree indexes two-dimensional data by recursively dividing a
square region into four quadrants. It is the standard structure
behind map rendering, game collision detection, and image
compression: queries only descend into overlapping quadrants.

## Region Quadtree vs Point Quadtree

Two different structures share the name:

- A **region quadtree** splits space at fixed midpoints. Each node
  covers a square; if it holds more points than a capacity
  threshold, it subdivides into four equal quadrants (NW, NE, SW,
  SE) and the points are redistributed. For images, a node
  subdivides while its region is not one solid colour, which is
  what makes it a compression format.
- A **point quadtree** stores one point per node, like a 2D binary
  search tree: the point's coordinates split the plane into four
  quadrants, and later points descend into the quadrant they fall
  in. Its shape depends on insertion order and can degenerate to
  O(n) depth, just like an unbalanced BST.

The region quadtree is the more common meaning and the rest of
this note uses it.

## Worked Example

Take the square [0,8) x [0,8) with capacity 2 points per node, and
insert (1,1), (2,6), (6,2), (6,6), (7,7). The root holds 5 points,
over capacity, so it subdivides at x = 4 and y = 4:

```text
NW [0,4)x[4,8): (2,6)          NE [4,8)x[4,8): (6,6), (7,7)
SW [0,4)x[0,4): (1,1)          SE [4,8)x[0,4): (6,2)
```

The NE quadrant holds exactly 2 points, at capacity, so
subdivision stops. Now query the rectangle [5,8) x [5,8): it
overlaps only the NE quadrant — NW and SW end at x = 4, SE ends at
y = 4 — so the search visits one leaf, tests its 2 points, and
returns both. Three quarters of the space was pruned without
touching a single point.

A minimal node sketch:

```csharp
class QuadNode
{
    public Rect Bounds;                 // this node's square
    public List<Point> Points = new();  // used while a leaf
    public QuadNode[]? Children;        // NW, NE, SW, SE once split

    public void Insert(Point p)
    {
        if (Children is not null)
        {
            ChildFor(p).Insert(p);
            return;
        }
        Points.Add(p);
        if (Points.Count > Capacity) Subdivide();
    }
}
```

## Complexity

With points spread reasonably evenly, depth is O(log n) and a
range query costs O(log n + k) for k reported points, plus the
nodes the rectangle boundary crosses. The worst case is O(n):
points clustered tightly together force deep subdivision (bounded
by coordinate precision), and a query covering the whole map
visits everything anyway. Nearest-neighbour search works by
best-first traversal, pruning quadrants whose closest possible
point cannot beat the current best.

## Pitfalls and When to Use

- Use half-open bounds ([0,4) and [4,8)) so points on a dividing
  line belong to exactly one quadrant; inconsistent boundary rules
  cause duplicates or lost points.
- Capacity is a tuning knob: larger leaves mean fewer nodes but
  more points scanned per query.
- Moving objects need removal and reinsertion; games often rebuild
  the tree each frame instead of updating it.
- For static point sets with exact nearest-neighbour queries, a
  k-d tree is often faster; quadtrees shine when the data is
  area-based or the subdivision itself is the point (maps, images).
- The 3D analogue is an octree, with eight children per node.

## Key Takeaways

- A region quadtree recursively quarters space at midpoints; a
  point quadtree splits at stored points, BST-style.
- Leaves subdivide when they exceed a point capacity.
- Range queries prune non-overlapping quadrants, giving roughly
  O(log n + k) behaviour on well-spread data.
- Half-open bounds keep boundary points in exactly one quadrant.
- Worst case is O(n) with clustered points or whole-map queries.
