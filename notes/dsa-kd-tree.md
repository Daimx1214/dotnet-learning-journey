# k-d Trees: Nearest Neighbours in k Dimensions

A k-d tree is a binary search tree generalised to points in k dimensions. Instead of
comparing one key at every node, each level of the tree splits space along a different
axis, cycling through the dimensions. It is the classic data structure for
nearest-neighbour search, range search, and other spatial queries over static point
sets: colour matching, location lookups, and machine-learning neighbour searches all
use it or a close relative.

## How the split works

At depth `d`, the splitting axis is `d mod k`. In 2D, the root splits on x, its
children split on y, their children on x again, and so on. Each node stores one point
and defines a splitting plane through that point, perpendicular to the current axis.
Points with a smaller coordinate on that axis go to the left subtree; points with a
larger coordinate go to the right. Geometrically, every node owns a rectangular region
of space, and the split plane cuts that region in two.

## Building a balanced tree with medians

Inserting points one by one can produce a degenerate, unbalanced tree, just like a
plain BST. For a static set, build top-down instead: at each node, sort the points by
the current axis, take the median as the node, and recurse on the two halves with the
next axis. This guarantees a balanced tree of height O(log n) and costs O(n log n)
with repeated sorting (O(n) with a linear-time median selection).

## Worked example: building the tree

Take the six points `(2,3), (5,4), (9,6), (4,7), (8,1), (7,2)`.

- Depth 0, split on x. Sorted by x: 2, 4, 5, **7**, 8, 9. The median point is `(7,2)`,
  which becomes the root. Left of it: `(2,3), (5,4), (4,7)`. Right: `(9,6), (8,1)`.
- Depth 1, split on y. Left group sorted by y: 3, **4**, 7, so `(5,4)` is the node,
  with `(2,3)` on its left and `(4,7)` on its right. Right group sorted by y: 1, **6**,
  so `(9,6)` is the node with `(8,1)` on its left.
- Depth 2 would split on x again, but every remaining group has one point.

```text
            (7,2)        <- split on x
           /     \
       (5,4)     (9,6)   <- split on y
       /   \     /
   (2,3) (4,7) (8,1)
```

## Nearest-neighbour search with pruning

Search descends as if inserting the query point, remembering the best (closest) point
found so far. The key optimisation happens on the way back up: at each node, compare
the distance from the query to the node's splitting plane with the current best
distance. If the plane is farther away than the best point, nothing on the other side
can possibly be closer, so that whole subtree is pruned. Otherwise the other side must
be explored too.

Query `(3,6)` against the tree above:

1. Root `(7,2)`: distance is sqrt(16 + 16) = sqrt(32) ≈ 5.66. Best = 5.66.
   Query x = 3 < 7, so descend left.
2. Node `(5,4)`: distance is sqrt(4 + 4) = sqrt(8) ≈ 2.83. Best = 2.83.
   Query y = 6 > 4, so descend right.
3. Node `(4,7)`: distance is sqrt(1 + 1) = sqrt(2) ≈ 1.41. Best = 1.41. Leaf, return.
4. Back at `(5,4)`: the splitting plane is y = 4, and the query is |6 - 4| = 2 away
   from it. Since 2 > 1.41, the left subtree (containing `(2,3)`) is pruned — every
   point there has y <= 4, so it is at least 2 away in y alone.
5. Back at the root: the plane is x = 7, which is |3 - 7| = 4 from the query.
   4 > 1.41, so the entire right subtree is pruned.

The nearest neighbour is `(4,7)` at distance ≈ 1.41, found after visiting only three
of the six points. Checking by brute force confirms it: `(5,4)` is ≈ 2.83 away,
`(2,3)` is ≈ 3.16, and everything else is farther.

## Complexity and the curse of dimensionality

In low dimensions (2–3) with well-spread points, nearest-neighbour search is roughly
O(log n) on average, because pruning discards most of the tree. The worst case is
still O(n). As dimensions grow, the picture collapses: distances between points
concentrate, the best-distance sphere almost always crosses every splitting plane, and
pruning stops working. This is the curse of dimensionality — beyond roughly 10–20
dimensions a k-d tree is often no faster than a linear scan, and approximate methods
(random projection trees, LSH, HNSW graphs) take over.

Other practical notes:

- Duplicates and equal coordinates need a consistent tie rule (for example, equal goes
  right) so search stays correct.
- The tree suits static data. Frequent inserts unbalance it; rebuild periodically or
  use a structure designed for updates.
- Range search ("all points in this rectangle") uses the same pruning idea and is
  where k-d trees shine most.

## Key Takeaways

- A k-d tree cycles the splitting axis by depth: axis = depth mod k.
- Median-based construction gives a balanced tree for static point sets.
- Nearest-neighbour search prunes a subtree when the splitting plane is farther than
  the best distance found so far.
- Pruning is powerful in 2–3 dimensions and fades as dimensionality grows.
