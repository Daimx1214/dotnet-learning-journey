# Tree Diameter and Centers

## The Problem

The diameter of a tree is the longest distance (in edges) between any two nodes. The center of a tree is the node (or pair of adjacent nodes) that minimises the maximum distance to all other nodes; that minimised maximum distance is the radius. Both are found with two breadth-first searches, no dynamic programming needed.

The key fact: in a tree, one end of a diameter is always a farthest node from any starting node. So pick any node `a`, find a farthest node `b` from it, then find a farthest node `c` from `b`. The distance `b` to `c` is the diameter, and the middle of the `b`-to-`c` path is the center (one node if the diameter is even, two adjacent nodes if it is odd).

## Worked Example

Tree with 7 nodes and edges: 1-2, 2-3, 3-4, 2-5, 5-6, 5-7.

```text
        1   4
         \ /
          2 - 3
          |
          5
         / \
        6   7
```

First BFS from node 1:

| Node | Distance from 1 |
|------|-----------------|
| 1 | 0 |
| 2 | 1 |
| 3 | 2 |
| 5 | 2 |
| 4 | 3 |
| 6 | 3 |
| 7 | 3 |

Farthest nodes are 4, 6 and 7 at distance 3. Pick `b = 4`. Second BFS from node 4:

| Node | Distance from 4 |
|------|-----------------|
| 4 | 0 |
| 3 | 1 |
| 2 | 2 |
| 1 | 3 |
| 5 | 3 |
| 6 | 4 |
| 7 | 4 |

The farthest distance is **4** (to nodes 6 and 7), so the diameter is 4. The diameter path is `4 - 3 - 2 - 5 - 6` (4 edges). Its middle is 2 edges from each end, landing exactly on node 2, so the unique center is node 2 and the radius is **2**.

Verify the radius directly with eccentricities (each node's farthest distance):

| Node | Farthest node | Eccentricity |
|------|---------------|--------------|
| 1 | 4 or 6 (3 edges) | 3 |
| 2 | 4 or 6 (2 edges) | **2** |
| 3 | 6 or 7 (3 edges) | 3 |
| 4 | 6 or 7 (4 edges) | 4 |
| 5 | 4 (3 edges) | 3 |
| 6 | 4 (4 edges) | 4 |
| 7 | 4 (4 edges) | 4 |

The minimum eccentricity is 2, attained only by node 2, confirming the unique center and radius 2. (In general the radius is `ceil(diameter / 2)`; an even diameter gives one center, an odd diameter gives the two middle nodes of the path.)

## Implementation

```csharp
// Returns (diameter, center) for an unweighted tree given as adjacency lists.
static (int Diameter, int Center) DiameterAndCenter(List<int>[] adj)
{
    int n = adj.Length;

    // BFS returning distances from start.
    int[] Bfs(int start)
    {
        var dist = Enumerable.Repeat(-1, n).ToArray();
        var q = new Queue<int>();
        dist[start] = 0;
        q.Enqueue(start);
        while (q.Count > 0)
        {
            int u = q.Dequeue();
            foreach (int v in adj[u])
                if (dist[v] == -1)
                {
                    dist[v] = dist[u] + 1;
                    q.Enqueue(v);
                }
        }
        return dist;
    }

    int[] d1 = Bfs(0);
    int b = Array.IndexOf(d1, d1.Max());       // one end of a diameter    int[] d2 = Bfs(b);
    int c = Array.IndexOf(d2, d2.Max());       // other end
    int diameter = d2[c];

    // A node lies on the b-c path exactly when d2[i] + d3[i] == diameter.
    // The center minimises max(d2[i], d3[i]) over those nodes.
    int[] d3 = Bfs(c);
    int center = b, best = int.MaxValue;
    for (int i = 0; i < n; i++)
    {
        if (d2[i] + d3[i] != diameter) continue;
        int ecc = Math.Max(d2[i], d3[i]);
        if (ecc < best) { best = ecc; center = i; }
    }
    return (diameter, center);
}
```

For weighted trees the same two-pass idea works with Dijkstra instead of BFS; the midpoint of the diameter path may fall inside an edge, giving two centers.

## Complexity

| Aspect | Bound |
|--------|-------|
| Time | `O(n)` — two BFS traversals |
| Space | `O(n)` |

## Key Takeaways

- Two BFS passes give the diameter: farthest from anywhere, then farthest from there.
- The center is the middle node of a diameter path; the radius is `ceil(diameter / 2)`.
- In the worked 7-node tree the diameter is 4 (path `4 - 3 - 2 - 5 - 6`), the unique center is node 2, and the radius is 2, confirmed by the eccentricity table (node 2's farthest distance is 2, every other node's is 3 or 4).
- With an even diameter the center is a single node; with an odd diameter it is the two middle nodes of the path.
- The same two-pass trick works for weighted trees if BFS is replaced with Dijkstra.
