# Push-Relabel (Goldberg-Tarjan) Max Flow

## The Idea: Preflow Instead of Paths

Augmenting-path algorithms (Ford-Fulkerson, Edmonds-Karp) push flow along one source-to-sink path at a time. Push-relabel works locally instead: it maintains a **preflow**, where nodes may temporarily hold more incoming flow than outgoing flow (an excess), and pushes that excess downhill towards the sink, one edge at a time. No path search is needed, which makes the algorithm easy to parallelize and fast in practice.

## Height Labels

Every node `v` has a height `h(v)`, an estimate of its distance to the sink in the residual graph. The source starts at height `|V|` and every other node at height 0. Flow is only pushed along an edge `u -> v` when `h(u) = h(v) + 1` — that is, strictly downhill by exactly one. The height function is a valid labelling as long as `h(u) <= h(v) + 1` for every residual edge, and the algorithm preserves that invariant.

## Push and Relabel Operations

A node `u` with excess flow `e(u) > 0` (and `u` not the source or sink) is **active**. While an active node exists:

- **Push(u, v):** if the residual capacity `c_f(u, v) > 0` and `h(u) = h(v) + 1`, push `delta = min(e(u), c_f(u, v))` units from `u` to `v`, updating the excesses and the residual capacities (including the reverse edge).
- **Relabel(u):** if `u` has excess but no downhill residual edge, raise `h(u)` to `1 + min{h(v) : c_f(u, v) > 0}` — the smallest height that creates a downhill edge.

Pushing moves excess towards the sink; relabelling lifts a stuck node until a downhill edge appears. The algorithm ends when no node is active, at which point the preflow is a flow and it is maximum.

```csharp
// Core loop (simplified): nodes indexed 0..n-1, s = source, t = sink.
while (true)
{
    int u = FindActiveNode();          // excess > 0, u != s, u != t
    if (u == -1) break;                // no active node: preflow is a max flow
    bool pushed = false;
    foreach (int v in Neighbours(u))
    {
        if (ResidualCapacity(u, v) > 0 && Height[u] == Height[v] + 1)
        {
            Push(u, v, Math.Min(Excess[u], ResidualCapacity(u, v)));
            pushed = true;
            if (Excess[u] == 0) break;
        }
    }
    if (!pushed) Relabel(u);
}
```

## Complexity: O(V²E) Generic Bound

With the operations above and a naive choice of which active node to process, the generic push-relabel algorithm runs in **O(V²E)** time. The bound comes from counting operations: there are O(V²) relabellings per node (each height rises at most 2|V|), O(VE) saturating pushes, and O(V²E) non-saturating pushes. Better selection rules improve this — FIFO selection gives O(V³), and the highest-label rule gives O(V²√E) — but the generic bound is the one to remember.

## Worked Example

Consider this network (capacities on the edges):

```text
s --10--> A --8--> t
s --5---> B --7--> t
A --3---> B
```

Start by saturating the source edges: push 10 units `s -> A` and 5 units `s -> B`. Node A has excess 10 and B has excess 5.

1. A pushes 8 units `A -> t` (height of A is 1, sink is 0). A still has excess 2.
2. A pushes its remaining 2 units `A -> B` (B's height is 0 after relabelling, so this edge is downhill). B now has excess 5 + 2 = 7.
3. B pushes 7 units `B -> t`. No node has excess left.

Total flow into the sink is 8 + 7 = **15**. The flow is `s -> A = 10`, `s -> B = 5`, `A -> t = 8`, `A -> B = 2`, `B -> t = 7`, and every capacity is respected: `A -> t` carries 8 of 8, `B -> t` carries 7 of 7.

## Verifying Optimality With Min-Cut

By the max-flow min-cut theorem, a flow is maximum exactly when its value equals the capacity of some cut. Two cuts both have capacity 15:

- Cut `{s}` vs `{A, B, t}`: the edges leaving the cut are `s -> A` (10) and `s -> B` (5), total **15**.
- Cut `{s, A, B}` vs `{t}`: the edges leaving the cut are `A -> t` (8) and `B -> t` (7), total **15**.

Since the flow value 15 equals a cut capacity, no larger flow exists and 15 is the maximum. Note that `A -> B` never crosses either cut, so its capacity of 3 does not limit the total — it only lets A hand its surplus to B.

## Key Takeaways

- Push-relabel maintains a preflow with excess at nodes and pushes flow downhill by height, with no path search.
- Flow moves only along edges where `h(u) = h(v) + 1`; a stuck node is relabelled to the smallest height that creates a downhill edge.
- The generic algorithm runs in O(V²E); FIFO selection improves this to O(V³).
- In the worked example the max flow is 15, achieved by sending 8 units via A and 7 via B.
- The min-cut theorem proves optimality: both the cut `{s}` and the cut `{s, A, B}` have capacity 15, matching the flow value.
