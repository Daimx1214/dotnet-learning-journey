# Stoer-Wagner Global Minimum Cut

The global minimum cut of an undirected weighted graph is the
smallest total weight of edges whose removal disconnects the graph,
with no specified source or sink. The Stoer-Wagner algorithm finds it
in O(V * E + V^2 log V) without any max-flow machinery.

## Minimum s-t cut phase

One phase grows a set `A` starting from an arbitrary vertex,
repeatedly adding the outside vertex most tightly connected to `A`
(largest total edge weight into `A`). Let `s` and `t` be the last two
vertices added. The cut separating `{t}` from the rest is a minimum
`s-t` cut, and its weight is the total weight of edges incident to
`t` at that moment.

```text
phase(graph):
    A = {arbitrary vertex}
    while A != all vertices:
        add the vertex v not in A maximising weight(v, A)
    s, t = last two added
    cutOfPhase = total weight of edges incident to t
    merge s and t into one super-vertex (sum parallel edge weights)
    return cutOfPhase
```

## The whole algorithm

Run phases, merging `s` and `t` after each, until one vertex remains.
The global minimum cut is the smallest `cutOfPhase` seen. The logic:
either some phase's cut is the global minimum, or `s` and `t` lie on
the same side of the global minimum cut, so merging them cannot
destroy it and it survives to a later phase.

## Implementation notes

A priority queue keyed by connection weight to `A`, with lazy
updates when edges are added, gives each phase O(E log V). Merging is
done by adding `t`'s adjacency weights into `s` and removing `t`;
parallel edges simply sum. Track the partition too if you need the
actual cut, not just its weight: each super-vertex remembers its
member set.

## Pitfalls and complexity

- Undirected graphs only; directed minimum cut needs max-flow based
  methods.
- Edge weights must be non-negative.
- The answer is a weight; recovering the partition requires storing
  the member set of `t` at the best phase.
- Total complexity is O(V * E + V^2 log V) with a binary heap; dense
  graphs can use a simple array scan for O(V^3), which is often
  faster in practice.
- A disconnected graph has minimum cut 0; handle it naturally rather
  than as a special case.

## Key Takeaways

- Each phase's last-added vertex `t` gives a minimum `s-t` cut for
  free from a maximum-adjacency ordering.
- Merge `s` and `t`, repeat, and take the smallest phase cut.
- No flow computation is needed; a priority queue suffices.
- Undirected, non-negative weights only.
