# Half-Plane Intersection

A half-plane is the set of points on one side of a line, described by a linear
inequality such as ax + by <= c. Intersecting many half-planes gives a convex
polygon (possibly empty or unbounded), because each half-plane is convex and
intersections of convex sets are convex. This is the geometry behind linear
programming in 2D, feasible-region problems, and clipping a polygon against a
set of constraints.

## Incremental Clipping

The simplest algorithm starts with a large bounding box and clips the current
convex polygon against one half-plane at a time, Sutherland-Hodgman style.
For each polygon edge from P to Q, compare which side of the line each endpoint
is on. Keep inside vertices, and whenever an edge crosses the line, insert the
intersection point. After processing all half-planes, the remaining polygon is
the intersection; if it becomes empty, the constraints are infeasible.

Because the polygon stays convex and gains at most one vertex per clip, n
half-planes cost O(n^2) in the worst case with this method. Sorting half-planes
by angle and sweeping with a deque (the standard O(n log n) approach) is faster
but much easier to get wrong, so incremental clipping is the right default for
moderate n.

## Worked Example

Take the constraints x >= 0, y >= 0, and x + y <= 4. The intersection is the
triangle with vertices (0, 0), (4, 0), (0, 4), whose area is 8. Now add the
constraint x <= 3. The vertex (4, 0) is cut off; the edge from (4, 0) to
(0, 4) crosses x = 3 at (3, 1), and the edge from (0, 0) to (4, 0) crosses at
(3, 0). The new polygon is (0, 0), (3, 0), (3, 1), (0, 4). Its area by the
shoelace formula is 7.5, which makes sense: the removed piece is a triangle
with base 1 and height 1, area 0.5, and 8 - 0.5 = 7.5.

```csharp
// Half-plane: a*x + b*y <= c. Returns the clipped polygon.
static List<(double X, double Y)> Clip(
    List<(double X, double Y)> poly, double a, double b, double c)
{
    var result = new List<(double X, double Y)>();
    if (poly.Count == 0) return result;
    double Value((double X, double Y) p) => a * p.X + b * p.Y - c;

    var prev = poly[^1];
    double prevVal = Value(prev);
    foreach (var curr in poly)
    {
        double currVal = Value(curr);
        if (currVal <= 0) // curr inside
        {
            if (prevVal > 0) result.Add(Cross(prev, curr, prevVal, currVal));
            result.Add(curr);
        }
        else if (prevVal <= 0) // leaving: add crossing only
        {
            result.Add(Cross(prev, curr, prevVal, currVal));
        }
        prev = curr; prevVal = currVal;
    }
    return result;

    static (double, double) Cross(
        (double X, double Y) p, (double X, double Y) q, double vp, double vq)
    {
        double t = vp / (vp - vq); // fraction along p->q where value hits 0
        return (p.X + t * (q.X - p.X), p.Y + t * (q.Y - p.Y));
    }
}
```

## Complexity and Pitfalls

Incremental clipping is O(n^2) worst case but with tiny constants; the
angle-sort deque method is O(n log n). The main pitfalls are numerical: points
exactly on the boundary (decide once whether <= counts as inside, and use a
small epsilon consistently), an initial bounding box that is too small and
silently cuts the true region, and duplicate or parallel half-planes, which
clipping handles naturally but the deque method must special-case. Also check
for an empty result after each clip and stop early.

## Key Takeaways

- Intersecting half-planes always yields a convex polygon, empty set, or
  unbounded region.
- Clip the polygon against one constraint at a time, inserting edge-crossing
  points; x >= 0, y >= 0, x + y <= 4, x <= 3 gives a quadrilateral of area 7.5.
- O(n^2) clipping is fine for moderate n; sort-by-angle is O(n log n).
- Be consistent about boundary inclusion and epsilon tolerance.
