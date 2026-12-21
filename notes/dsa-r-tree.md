# R-Trees: Indexing Rectangles and Spatial Data

A k-d tree indexes points. Real spatial data — building footprints, delivery zones,
map features, game objects with size — consists of rectangles (or shapes approximated
by rectangles). The R-tree, introduced by Antonin Guttman in 1984, is the standard
index for such data: a balanced tree where every node stores the minimum bounding
rectangle (MBR) of everything beneath it.

## Structure

- Each leaf entry stores an object's MBR plus a pointer to the object.
- Each internal entry stores the MBR that encloses all entries in the child node, plus
  a pointer to that child.
- Nodes hold between `m` and `M` entries (for example, at least 2 and at most 4 in a
  small tree; real systems use larger fan-outs). All leaves sit at the same depth, so
  the tree stays balanced like a B-tree.

The crucial difference from a B-tree or k-d tree: **sibling MBRs may overlap**. A
point or rectangle can belong under several branches geometrically, so search may need
to follow multiple paths. Overlap is the price of indexing extended objects, and most
R-tree design is about keeping overlap and "dead space" (empty area inside an MBR)
small.

## Search

To find all objects intersecting a query rectangle, start at the root and recurse into
every child whose MBR intersects the query. If a node's MBR does not intersect, nothing
beneath it can either, so the whole subtree is pruned. The better the MBRs hug their
contents, the more pruning happens.

## Insert: choose-leaf by least enlargement

Insertion descends choosing, at each level, the child whose MBR needs the least
enlargement (area increase) to contain the new rectangle; ties break toward the
smaller MBR. If the target leaf overflows beyond `M` entries, it splits into two nodes
and the split can propagate up, possibly creating a new root. Split quality matters:
the classic quadratic split picks the two entries that waste the most area together as
seeds for the two new nodes, then assigns each remaining entry to whichever group needs
less enlargement.

## Worked example

Suppose a tree with two leaves under the root:

```text
Leaf 1: A = (0,0)-(2,2),  B = (1,1)-(3,3)   MBR = (0,0)-(3,3), area 9
Leaf 2: C = (5,5)-(7,7),  D = (6,4)-(8,6)   MBR = (5,4)-(8,7), area 9
Root MBR = (0,0)-(8,7)
```

Insert `E = (2,0)-(4,1)`:

- Into leaf 1: the MBR would grow to `(0,0)-(4,3)`, area 12. Enlargement = 12 - 9 = 3.
- Into leaf 2: the MBR would grow to `(2,0)-(8,7)`, area 42. Enlargement = 42 - 9 = 33.

Least enlargement wins, so E goes into leaf 1, whose MBR becomes `(0,0)-(4,3)`. That
makes intuitive sense: E sits next to A and B, far from C and D.

Now query with rectangle `Q = (2.5, 0.5)-(3.5, 1.5)` ("what overlaps this area?"):

- Leaf 1's MBR `(0,0)-(4,3)` intersects Q, so descend. Inside: A `(0,0)-(2,2)` does
  not reach x = 2.5, so no. B `(1,1)-(3,3)` overlaps Q in x from 2.5 to 3 and y from 1
  to 1.5, so yes. E `(2,0)-(4,1)` overlaps in x from 2.5 to 3.5 and y from 0.5 to 1,
  so yes.
- Leaf 2's MBR `(5,4)-(8,7)` starts at x = 5, entirely right of Q, so the whole leaf
  is pruned without inspecting C or D.

Result: B and E, found while examining only one of the two leaves.

## R-tree vs quadtree vs k-d tree

| | k-d tree | Quadtree | R-tree |
| --- | --- | --- | --- |
| Data | Points | Points/regions | Rectangles/objects |
| Space partition | Split planes | Fixed quadrants | Data-driven MBRs |
| Overlap between siblings | None | None | Allowed |
| Balanced | If built by median | Not necessarily | Yes |
| Typical use | Nearest neighbour | Images, collision | GIS, spatial databases |

Quadtrees partition space itself, so empty regions still cost nodes and objects
crossing quadrant boundaries are awkward. R-trees partition the data, so they adapt to
clustering — dense city centres and empty countryside are handled by the same tree.

## Where R-trees are used

PostGIS builds its spatial indexes on a GiST implementation of the R-tree idea, which is
what makes `ST_Intersects` and nearest-neighbour (`<->`) queries fast over millions of
geometries. SQL Server spatial indexes, SQLite's R*Tree module, and MongoDB's 2dsphere
index all use R-tree variants. Any time a database answers "what is inside / near this
area" quickly, an R-tree or descendant is almost certainly underneath.

Variants worth knowing by name: R*-tree (better splits and forced reinsertion, the
usual default), R+-tree (no overlap, but objects may be stored in several leaves), and
Hilbert R-tree (orders entries by a space-filling curve).

## Key Takeaways

- Every node stores the minimum bounding rectangle of its subtree; siblings may
  overlap.
- Search prunes any subtree whose MBR does not intersect the query rectangle.
- Insert chooses the leaf needing least MBR enlargement, splitting overflowing nodes.
- R-trees index extended objects and clustered data, unlike point-focused k-d trees.
