# Disjoint Set Union (Union-Find)

Disjoint Set Union (DSU), also called Union-Find, maintains a
collection of disjoint sets with two operations: **find** the
representative of the set containing an element, and **union**
two sets into one. It is the standard tool for connectivity
questions: which nodes are already connected, does adding this
edge create a cycle, how many components are there.

## The Representation

Each set is a tree. Every element points to a parent, and the
root of the tree is the set's representative. Initially every
element is its own root, so `parent[i] = i` for all `i`.

```csharp
int[] parent = new int[n];
int[] size = new int[n];
for (int i = 0; i < n; i++) { parent[i] = i; size[i] = 1; }
```

## Path Compression

`Find(x)` follows parent pointers to the root. Path compression
makes every node visited along the way point directly at the
root, so the tree flattens itself as it is used:

```csharp
int Find(int x)
{
    if (parent[x] != x)
        parent[x] = Find(parent[x]); // point at the root on the way back
    return parent[x];
}
```

After `Find` runs on a deep chain once, every node on that chain
points straight at the root. The next `Find` on any of them is
O(1).

## Union by Rank or Size

`Union(a, b)` finds both roots and attaches the smaller tree
under the larger one. Union by size attaches by number of
elements; union by rank attaches by tree height. Either keeps
the tree height logarithmic.

```csharp
bool Union(int a, int b)
{
    int ra = Find(a), rb = Find(b);
    if (ra == rb) return false; // already in the same set

    if (size[ra] < size[rb]) (ra, rb) = (rb, ra); // ra is the larger set
    parent[rb] = ra;
    size[ra] += size[rb];
    return true;
}
```

The `false` return is useful: in Kruskal's algorithm it means
the edge connects two vertices already in the same component,
so adding it would create a cycle and it is skipped.

## Amortized Cost: alpha(n)

Path compression plus union by rank/size gives an amortized cost
of **O(alpha(n))** per operation, where alpha is the inverse
Ackermann function. alpha(n) grows so slowly that for every
practically sized input — even n = 10^100 — alpha(n) is at most
5. In practice, DSU operations are effectively constant time.
Either optimization alone gives O(log n); it is the combination
that reaches alpha(n).

## Worked Example

Start with 6 elements, `0..5`, and apply these unions in order:
`Union(0, 1)`, `Union(2, 3)`, `Union(1, 2)`, `Union(4, 5)`,
`Union(3, 4)`.

- `Union(0, 1)`: roots 0 and 1, equal size. Attach 1 under 0.
  `parent = [0, 0, 2, 3, 4, 5]`, sizes `[2, 1, 1, 1, 1, 1]`.
- `Union(2, 3)`: attach 3 under 2.
  `parent = [0, 0, 2, 2, 4, 5]`, sizes `[2, 1, 2, 1, 1, 1]`.
- `Union(1, 2)`: `Find(1) = 0`, `Find(2) = 2`, both size 2.
  Tie-break: attach 2 under 0.
  `parent = [0, 0, 0, 2, 4, 5]`, sizes `[4, 1, 2, 1, 1, 1]`.
- `Union(4, 5)`: attach 5 under 4.
  `parent = [0, 0, 0, 2, 4, 4]`, sizes `[4, 1, 2, 1, 2, 1]`.
- `Union(3, 4)`: `Find(3) = 0` (via 2), `Find(4) = 4`.
  Size 4 beats size 2, so attach 4 under 0.
  `parent = [0, 0, 0, 2, 0, 4]`, sizes `[6, 1, 2, 1, 2, 1]`.

All six elements are now in one set with root 0. A final
`Find(3)` follows `3 -> 2 -> 0` and compresses 3 to point
directly at 0, giving the final parent array:

```
parent = [0, 0, 0, 0, 0, 4]
```

Note that `parent[4]` is still 0 and `parent[5]` is still 4 —
only the nodes on the path that `Find` actually walked get
compressed. A later `Find(5)` would compress 5 to 0 as well.

## When to Use It

- Kruskal's minimum spanning tree: sort edges by weight, union
  the endpoints, skip edges whose endpoints are already
  connected.
- Counting connected components, and answering "are these two
  nodes connected?" queries online.
- Percolation, image segmentation (connected regions), and
  cycle detection in an undirected graph.
- DSU does not support splitting a set efficiently. If sets must
  be divided as well as merged, a different structure is needed.

## Key Takeaways

- DSU stores each set as a tree whose root is the set
  representative; `Find` locates the root and `Union` merges
  two trees.
- Path compression flattens the tree on every `Find`, so
  repeated lookups on the same nodes become O(1).
- Union by size or rank attaches the smaller tree under the
  larger one, keeping the height logarithmic.
- Together the two optimizations give amortized O(alpha(n))
  per operation — effectively constant time, since alpha(n) <= 5
  for any realistic n.
- In the worked example, the five unions over elements 0..5
  end with all elements under root 0 and, after a `Find(3)`,
  the parent array `[0, 0, 0, 0, 0, 4]`.
- `Union` returning `false` means the elements were already
  connected — the standard cycle test in Kruskal's algorithm.
