# Boruvka's Minimum Spanning Tree Algorithm

Kruskal sorts all edges; Prim grows one tree. Boruvka's algorithm,
the oldest MST algorithm (1926), grows **many trees at once**: in
each round, every connected component independently picks its
cheapest outgoing edge, and all those edges are added to the MST
simultaneously. Components merge, the number of components at least
halves each round, and the algorithm finishes in O(log V) rounds —
O(E log V) total with a union-find structure.

The core fact is the **cut property**: for any cut of the graph, the
lightest edge crossing it belongs to *some* MST. Each component's
cheapest outgoing edge is the lightest edge crossing that
component's cut, so it is safe to take all of them at once. Two
components may even pick the same edge (each other's cheapest), and
that edge is added only once.

## The Algorithm

```
Repeat until one component remains:
    For each component, find its cheapest edge to a different component.
    Add all those edges to the MST (skipping duplicates).
    Merge the connected components.
```

Because every component merges with at least one other component per
round, the component count at least halves each round, so there are
at most log₂ V rounds.

## Worked Example

Graph with 6 nodes and 10 edges:

```
A-B 4    A-C 3    A-F 9
B-C 1    B-D 2
C-D 5    C-E 6
D-E 7    D-F 8
E-F 2
```

**Round 1** — each node's cheapest outgoing edge:

| Node | Cheapest edge | Weight |
| --- | --- | --- |
| A | A-C | 3 |
| B | B-C | 1 |
| C | B-C | 1 |
| D | B-D | 2 |
| E | E-F | 2 |
| F | E-F | 2 |

Distinct edges added: A-C (3), B-C (1), B-D (2), E-F (2).
Components after merging: {A, B, C, D} and {E, F}.
Running total: 3 + 1 + 2 + 2 = 8.

**Round 2** — each component's cheapest edge to the *other*
component:

- {A, B, C, D} looks outward: A-F 9, C-E 6, D-F 8 → cheapest is
  C-E (6).
- {E, F} looks outward: C-E 6, A-F 9, D-F 8 → cheapest is C-E (6).

Both components pick the same edge, C-E (6), added once.
Components merge into one: {A, B, C, D, E, F}. Done.

**MST edges:** B-C (1), B-D (2), E-F (2), A-C (3), C-E (6).
**MST total weight:** 1 + 2 + 2 + 3 + 6 = **14**.

Cross-check with Kruskal: edges sorted by weight are 1, 2, 2, 3, 4,
5, 6, ... Kruskal takes B-C (1), B-D (2), E-F (2), A-C (3), skips
A-B (4, same component) and C-D (5, same component), then takes
C-E (6) to connect the two halves — the same five edges, total 14.
Both algorithms agree, as they must.

## Implementation Sketch

```csharp
// Union-Find tracks components; each round scans all edges once.
int BoruvkaMstWeight(int nodeCount, List<(int U, int V, int W)> edges)
{
    var uf = new UnionFind(nodeCount);
    int total = 0, components = nodeCount;

    while (components > 1)
    {
        // cheapest[v] = index of the cheapest edge leaving component v's root
        int[] cheapest = Enumerable.Repeat(-1, nodeCount).ToArray();

        for (int i = 0; i < edges.Count; i++)
        {
            var (u, v, w) = edges[i];
            int ru = uf.Find(u), rv = uf.Find(v);
            if (ru == rv) continue; // internal edge, ignore

            if (cheapest[ru] == -1 || edges[cheapest[ru]].W > w) cheapest[ru] = i;
            if (cheapest[rv] == -1 || edges[cheapest[rv]].W > w) cheapest[rv] = i;
        }

        bool merged = false;
        for (int root = 0; root < nodeCount; root++)
        {
            int i = cheapest[root];
            if (i == -1) continue;
            var (u, v, w) = edges[i];
            if (uf.Union(u, v)) { total += w; components--; merged = true; }
        }
        if (!merged) break; // graph is disconnected: no spanning tree exists
    }
    return total;
}
```

## When to Use It

- Parallel and distributed MST: each component's cheapest edge can
  be found independently, which is why Boruvka is the basis of
  parallel MST algorithms.
- Very large graphs where sorting all edges up front (Kruskal) is
  expensive, or where the graph arrives as a stream.
- Teaching the cut property: it is the most direct demonstration
  that many safe edges can be taken at once.

## Trade-Offs

- O(E log V) is worse than Prim's O(E log V) with a Fibonacci heap
  in the sequential case, and worse than Kruskal when edges are
  already sorted.
- Each round scans every edge, so sparse graphs with many rounds
  pay repeated full scans.
- It needs a union-find (or equivalent) and care with duplicate
  edges — two components picking the same edge must add it once.
- On a disconnected graph it stops with a minimum spanning *forest*;
  the `merged` check above detects that.

## Key Takeaways

- Each round, every component adds its cheapest outgoing edge —
  safe by the cut property — so components at least halve per round.
- Worked example (6 nodes, 10 edges): round 1 adds A-C (3), B-C
  (1), B-D (2), E-F (2); round 2 adds C-E (6); MST total = **14**,
  matching Kruskal edge for edge.
- Runs in O(log V) rounds, O(E log V) total with union-find.
- Its real strength is parallelism: components choose edges
  independently, unlike Prim's single growing tree.
- On a disconnected graph it yields a minimum spanning forest, not
  a tree.
