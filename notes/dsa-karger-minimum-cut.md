# Karger's Randomized Minimum Cut Algorithm

Karger's algorithm finds a global minimum cut of an undirected
graph by repeatedly contracting random edges until two supernodes
remain; the edges between them form a cut. Repeating it enough
times makes failure as unlikely as needed.

## The Algorithm

1. While more than two supernodes remain, pick an edge uniformly at
   random (in a weighted graph, with probability proportional to
   its weight) and contract it: merge its endpoints, delete
   self-loops, and keep parallel edges.
2. When two supernodes remain, output the edges crossing between
   them as the cut.

```csharp
// One run: contract random edges until 2 supernodes are left.
// Keep parallel edges; they make dense regions contract faster.
while (supernodeCount > 2)
{
    var (u, v) = edges[random.Next(edges.Count)];
    Merge(u, v);            // union-find style relabelling
    RemoveSelfLoops();
    supernodeCount--;
}
int cutSize = edges.Count(e => Find(e.U) != Find(e.V));
```

The intuition: a minimum cut has few edges, so random contractions
are unlikely to pick one of them. If no cut edge is ever
contracted, the two final supernodes are exactly the two sides of
that cut.

## Success Probability

Fix one minimum cut with k edges. When r supernodes remain, every
supernode has degree at least k (any single supernode is itself a
cut), so the graph has at least rk/2 edges and the chance of
contracting one of the k cut edges is at most k / (rk/2) = 2/r.
Surviving every step from r = n down to r = 3 has probability at
least

```text
prod_{r=3}^{n} (1 - 2/r)  =  2 / (n(n-1))  =  1 / C(n, 2)
```

That looks small, but repetitions multiply: after t independent
runs the failure probability is at most (1 - 1/C(n,2))^t, which is
at most e^(-t/C(n,2)). Running C(n,2) * ln n times brings failure
below 1/n. Concretely, for n = 10 the single-run bound is
2/(10*9) = 1/45 ≈ 2.2%, and 45 * ln(100) ≈ 207.2, so 208 runs
push the failure probability under 1%.

## Worked Example

Take the 4-cycle A-B-C-D-A with unit weights. Every vertex has
degree 2, and the minimum cut is 2 (isolate any single vertex, or
split {A, B} from {C, D}). The bound promises success probability
at least 2/(4*3) = 1/6, but here every run succeeds: contract any
edge, say A-B, giving supernodes {A,B}, C, D with edges {A,B}-C,
C-D, D-{A,B}. Contracting any of these three edges leaves a cut of
exactly 2 — for example contracting C-D leaves {A,B} vs {C,D} with
crossing edges B-C and D-A. The bound is a worst-case guarantee,
and many graphs are far kinder.

## Pitfalls and When to Use

- Parallel edges must be kept after contraction; deleting them
  changes the probabilities and breaks the analysis.
- In weighted graphs, sample edges proportionally to weight, not
  uniformly.
- The algorithm finds a global minimum cut, not an s-t cut; for a
  specified pair, use max-flow instead.
- One run is not enough on large graphs — budget the repetitions
  from the bound, and keep the best cut seen across runs.
- A simple implementation costs O(n^2) per run, so the repeated
  version is roughly O(n^4 log n); Karger-Stein contraction
  improves this substantially when performance matters.

## Key Takeaways

- Contract random edges until two supernodes remain; the crossing
  edges are the cut.
- A fixed minimum cut survives one run with probability at least
  2/(n(n-1)).
- C(n,2) ln n repetitions bring failure probability below 1/n.
- Keep parallel edges, and sample weighted edges by weight.
- It solves global min cut, not s-t min cut.
