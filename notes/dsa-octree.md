# Octrees: Splitting 3D Space into Eight

An octree is a tree that recursively divides a cube of 3D space into eight smaller cubes
(octants). It is the 3D analogue of a quadtree, and it shows up wherever a program must answer
"what is near this point?" quickly: collision detection in games, frustum culling in renderers,
point-cloud processing, and voxel worlds. Instead of testing every object against every other
object, you only test objects that share a small region of space.

## How the split works

Each node owns an axis-aligned cube, described by its centre and half-size. When a leaf node holds
more points than a chosen capacity (say 4 or 8) and the depth limit has not been reached, it
subdivides: three cutting planes through the centre, one perpendicular to each axis, produce eight
children, each with half the side length. A point's child index is just three comparisons packed
into bits:

```text
index = (x >= centreX ? 4 : 0) | (y >= centreY ? 2 : 0) | (z >= centreZ ? 1 : 0)
```

Subdivision is lazy — empty regions of space never get nodes — so a sparse scene costs far less
memory than a uniform grid over the same volume. A fully subdivided tree is another story: depth 3
already means 1 + 8 + 64 + 512 = 585 nodes, which is why real implementations only split where
points actually are.

## Worked example: four points in a cube

Take the root cube `[0, 8)` on every axis, so the centre is `(4, 4, 4)` and the half-size is 4.
Insert four points and compute each octant index:

- `A = (1, 1, 1)`: below centre on all axes, index `0`.
- `B = (2, 6, 1)`: only y is above centre, index `2`.
- `C = (6, 6, 6)`: above centre on all axes, index `4 + 2 + 1 = 7`.
- `D = (7, 1, 2)`: only x is above centre, index `4`.

All four land in different octants, so after one subdivision each point sits alone in a cube of
side 4 (volume 64, versus 512 for the root). Now query the box `[0, 4) x [0, 4) x [0, 4)` — "what
is in the low corner?" The query box intersects only octant 0, so the search descends into that
one child, finds `A`, and prunes the other seven children without touching `B`, `C`, or `D`. A
linear scan would have tested all four points; the tree tested one.

The same pruning powers collision broadphase. Brute force over 4 objects checks 4 x 3 / 2 = 6
pairs. With an octree you only pair-test objects whose leaf cubes overlap or touch, which in a
spread-out scene is close to zero pairs. The win grows with n: brute force is O(n^2), while a
balanced octree keeps each object's candidate set roughly constant, giving near O(n) broadphase
behaviour.

## A minimal C# implementation

```csharp
public sealed class OctreeNode
{
    private const int Capacity = 4;
    private readonly Vector3 _centre; private readonly float _half;
    private readonly List<Vector3> _points = new();
    private OctreeNode[]? _children;
    public OctreeNode(Vector3 centre, float half) { _centre = centre; _half = half; }
    private int OctantOf(Vector3 p) =>
        (p.X >= _centre.X ? 4 : 0) | (p.Y >= _centre.Y ? 2 : 0) | (p.Z >= _centre.Z ? 1 : 0);
    public bool Insert(Vector3 p)
    {
        if (Math.Abs(p.X - _centre.X) > _half || Math.Abs(p.Y - _centre.Y) > _half ||
            Math.Abs(p.Z - _centre.Z) > _half) return false; // outside this cube
        if (_children is null && _points.Count < Capacity) { _points.Add(p); return true; }
        _children ??= CreateChildren();
        return _children[OctantOf(p)].Insert(p);
    }
    private OctreeNode[] CreateChildren()
    {
        var kids = new OctreeNode[8];
        float q = _half / 2f;
        for (int i = 0; i < 8; i++)
        {
            var offset = new Vector3((i & 4) != 0 ? q : -q,
                (i & 2) != 0 ? q : -q, (i & 1) != 0 ? q : -q);
            kids[i] = new OctreeNode(_centre + offset, q);
        }
        foreach (var p in _points) kids[OctantOf(p)].Insert(p);
        _points.Clear();
        return kids;
    }
}
```

## Complexity, use cases, and pitfalls

Insert and point lookup descend one path, so both are O(depth), and depth is O(log n) when points
are reasonably spread. Range queries visit only nodes whose cubes intersect the query box. The
worst case is clustered data: if thousands of points share nearly the same coordinates,
subdivision keeps splitting until the depth cap stops it, and one leaf ends up holding them all —
queries there degrade to a linear scan. Always set a maximum depth.

Other practical pitfalls:

- Objects with size (not points) may straddle octant boundaries. Common fixes are
  storing them in the smallest node that fully contains them, or duplicating them
  into every leaf they touch. Each choice trades query speed against update cost.
- Moving objects need remove-and-reinsert each frame, or a "loose" octree whose
  nodes are larger than their nominal cube so small movements stay inside one node.
- For mostly static scenes, a BVH usually beats an octree; octrees shine when the
  world is naturally voxel-shaped or points arrive and leave constantly.

## Key Takeaways

- An octree splits a cube into 8 octants; a point's child is three comparisons
  packed into a 3-bit index.
- Lazy subdivision means empty space costs no nodes, but a full tree grows fast
  (585 nodes at depth 3), so split only where points are.
- Range queries and collision broadphase prune whole subtrees whose cubes do not
  intersect the query.
- Set a depth cap: clustered points otherwise subdivide forever and degrade to a
  linear scan in one leaf.
