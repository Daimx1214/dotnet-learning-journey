# Closest Pair of Points (Divide and Conquer)

Given `n` points in the plane, find the two with the smallest
Euclidean distance. Brute force checks all pairs in O(n^2). The
classic divide-and-conquer algorithm solves it in O(n log n) and is a
standard example of a clever merge step.

## The divide step

Sort points by x. Split the set in half by a vertical line, solve
each half recursively, and let `d` be the smaller of the two answers.
Any closer pair must cross the dividing line, with one point in each
half, and both points within distance `d` of the line.

## The strip step

Collect the points in the vertical strip of width `2d` around the
line, sorted by y. For each point in the strip, compare it only with
the next few points in y order whose y differs by less than `d`.
A packing argument shows at most a constant number (7 in the usual
analysis) of such points can exist, because points within one half
are already at least `d` apart.

```text
closest(points sorted by x):
    if n <= 3: brute force
    mid = n / 2; lineX = points[mid].x
    d = min(closest(left half), closest(right half))
    strip = points with |x - lineX| < d, sorted by y
    for each p in strip:
        for q in next points in strip while q.y - p.y < d:
            d = min(d, distance(p, q))
    return d
```

Keeping the strip sorted by y through the recursion (merge-sort
style) is what makes the total O(n log n) instead of O(n log^2 n).

## Worked intuition

If `d` is small, the strip is narrow and contains few points, so the
merge is cheap. If `d` is large, the halves were sparse, and again
few points fall in the strip relative to `n`. Either way the strip
work stays linear per level.

## Pitfalls and complexity

- Comparing squared distances avoids `sqrt` until the very end;
  remember the strip tests must then use `d^2` consistently.
- Duplicate points give distance 0 immediately; early-exit saves
  time and avoids degenerate strips.
- Sorting the strip by y from scratch at each level gives
  O(n log^2 n), still fine for moderate `n` but not the classic
  bound.
- Floating-point coordinates: use `double` and compare with a small
  epsilon only when reporting, not inside the recursion.

## Key Takeaways

- Split by x, recurse, then only cross pairs within `d` of the line
  can improve the answer.
- The y-sorted strip needs only constant comparisons per point.
- Merge-sort discipline on y gives O(n log n) total.
- Work with squared distances; take one `sqrt` at the end.
