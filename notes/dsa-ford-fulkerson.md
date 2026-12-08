# Ford-Fulkerson Max Flow

Given a directed graph with a source `s`, a sink `t`, and a
capacity on every edge, the **maximum flow** is the largest amount
that can be pushed from `s` to `t` without exceeding any edge's
capacity and without accumulating flow at intermediate vertices
(flow in equals flow out).

The **Ford-Fulkerson method** finds it by repeatedly sending flow
along an **augmenting path** — a path from `s` to `t` in the
**residual graph** — until no such path exists.

## The Residual Graph

For every edge `u -> v` with capacity `c` carrying flow `f`,
the residual graph has:

- a **forward edge** `u -> v` with residual capacity `c - f`
  (how much more flow can be pushed), and
- a **backward edge** `v -> u` with residual capacity `f` (how
  much flow can be cancelled).

The backward edge is the crucial idea: it lets a later augmenting
path undo a bad earlier choice by routing flow back along an
edge. Without it, a greedy choice of paths can get stuck below
the maximum flow.

The bottleneck of a path is the smallest residual capacity along
it; augmenting by that amount keeps every capacity respected.
The method stops when `t` is unreachable from `s` in the residual
graph, and the **max-flow min-cut theorem** guarantees the flow
is then maximum: its value equals the capacity of the smallest
cut separating `s` from `t`.

```csharp
// Edmonds-Karp: Ford-Fulkerson with BFS for the augmenting path.
// cap[u][v] is the residual capacity matrix.
static int MaxFlow(int[,] cap, int s, int t)
{
    int n = cap.GetLength(0);
    int flow = 0;
    var parent = new int[n];

    while (true)
    {
        Array.Fill(parent, -1);
        var q = new Queue<int>();
        q.Enqueue(s);
        parent[s] = s;
        while (q.Count > 0 && parent[t] == -1)
        {
            int u = q.Dequeue();
            for (int v = 0; v < n; v++)
                if (parent[v] == -1 && cap[u, v] > 0)
                {
                    parent[v] = u;
                    q.Enqueue(v);
                }
        }
        if (parent[t] == -1) break; // no augmenting path left

        int bottleneck = int.MaxValue;
        for (int v = t; v != s; v = parent[v])
            bottleneck = Math.Min(bottleneck, cap[parent[v], v]);

        for (int v = t; v != s; v = parent[v])
        {
            cap[parent[v], v] -= bottleneck; // forward edge
            cap[v, parent[v]] += bottleneck; // backward edge
        }
        flow += bottleneck;
    }
    return flow;
}
```

## Ford-Fulkerson vs Edmonds-Karp

The method itself does not say *how* to find the augmenting
path. Picking paths arbitrarily (e.g. DFS) is correct, but with
irrational capacities it may never terminate, and with integer
capacities it can take O(E · |f|) augmentations — one unit at a
time on a bad graph.

**Edmonds-Karp** fixes the path choice: always take the
**shortest** augmenting path, found by BFS. That bounds the
number of augmentations by O(V · E), giving total time
**O(V · E^2)**. In practice, use Edmonds-Karp (or Dinic's
algorithm, O(V^2 · E)) unless the graph is tiny.

## Worked Example

Graph with source `s`, sink `t`, and intermediate vertices `a`
and `b`. Capacities:

```text
s -> a : 10     s -> b : 10
a -> b :  2     a -> t :  8
b -> t : 10
```

Augmenting paths (any order works here; this order is chosen to
show the interesting step):

1. `s -> a -> t`: bottleneck `min(10, 8) = 8`. Flow `8`.
   Residual: `s -> a` has 2 left, `a -> t` has 0 left.
2. `s -> a -> b -> t`: bottleneck `min(2, 2, 10) = 2`. Flow
   `8 + 2 = 10`. Residual: `s -> a` has 0 left, `a -> b` has
   0 left, `b -> t` has 8 left.
3. `s -> b -> t`: bottleneck `min(10, 8) = 8`. Flow
   `10 + 8 = 18`. Residual: `s -> b` has 2 left, `b -> t`
   has 0 left.

Now `t` is unreachable from `s`: `a -> t` and `b -> t` are
saturated, and `s -> a` is saturated, so no path remains. The
maximum flow is **18**.

Check the min cut: the cut `{s, a, b} | {t}` has capacity
`a -> t (8) + b -> t (10) = 18`, matching the flow, as the
max-flow min-cut theorem requires. Flow conservation also
holds: `a` receives 10 and sends `8 + 2 = 10`; `b` receives
`2 + 8 = 10` and sends 10.

## When to Use It

- Bipartite matching and assignment problems (as a flow with
  unit capacities), generalisations of Hopcroft-Karp.
- Network throughput, pipeline and supply-chain capacity.
- Image segmentation and project selection, via min-cut
  reductions.
- Any problem that reduces to "how much can get from A to B
  through limited pipes".

## Trade-Offs

- Ford-Fulkerson with DFS path choice is simple but can be
  slow on adversarial inputs; Edmonds-Karp or Dinic's is the
  safer default.
- The residual-graph implementation needs the backward edges
  from the start — forgetting them is the classic bug that
  silently returns a suboptimal flow.
- For very large graphs, push-relabel algorithms are faster in
  practice than any augmenting-path method.

## Key Takeaways

- Ford-Fulkerson repeatedly augments along paths in the
  residual graph until the sink is unreachable.
- Backward edges with residual capacity equal to the current
  flow let later paths undo earlier greedy choices.
- Edmonds-Karp (BFS for the shortest augmenting path) runs in
  O(V · E^2) and avoids the pathological cases of arbitrary
  path choice.
- On the example graph (`s->a 10, s->b 10, a->b 2, a->t 8,
  b->t 10`), the augmenting paths push 8, then 2, then 8, for a
  maximum flow of 18, matching the min cut of 18.
- The method stops exactly when the flow value equals the
  minimum cut capacity (max-flow min-cut theorem).
