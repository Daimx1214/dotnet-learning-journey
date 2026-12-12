# Gomory-Hu Tree

In an undirected weighted graph, the minimum cut between a pair of
vertices is the cheapest set of edges whose removal separates them
— equivalently, by max-flow min-cut, the value of a maximum flow
between them. There are n(n-1)/2 pairs, but a Gomory-Hu tree
encodes every pair's minimum cut in a single tree on the same
vertices, built with only n-1 max-flow computations.

## The Key Property

Build a weighted tree T on the graph's vertices. For any two
vertices s and t:

- The minimum s-t cut value in the graph equals the minimum edge
  weight on the path between s and t in T.
- Removing that minimum edge splits T into two parts, and that
  partition is an actual minimum s-t cut in the original graph.

The tree's edges are not required to be edges of the graph, and
their weights are cut values, not original capacities.

## Worked Example

Consider four vertices with edges A-B = 5, B-C = 5, A-C = 1, and
C-D = 2. Checking the cuts by hand:

- A-B: separating {A} costs 5 + 1 = 6; {A, C, D} vs {B} costs
  5 + 5 = 10; {A, D} vs {B, C} costs 5 + 1 = 6. Minimum is 6.
- A-C: {A} costs 6; {A, B} vs {C, D} costs 1 + 5 = 6. Minimum 6.
- B-C: {A, B} vs {C, D} costs 6, and no cut is cheaper. Minimum 6.
- Anything vs D: the single edge C-D = 2 is the bottleneck, so
  A-D, B-D, and C-D all have minimum cut 2.

A Gomory-Hu tree for this graph is the path A-B-C-D with weights
6, 6, 2:

```text
A --6-- B --6-- C --2-- D
```

Verify the property: the A-C path has minimum edge weight 6,
matching the A-C cut; the B-D path's minimum is 2, matching the
B-D cut; A-B and B-C read off 6 directly. Note the weight 6
appears even though no graph edge exceeds 5. Removing the A-B tree
edge gives the partition {A} vs {B, C, D}, a genuine minimum A-B
cut of capacity 6; removing B-C instead gives {A, B} vs {C, D},
also capacity 6 — ties mean several minimum cuts exist, and the
tree exhibits one of them.

## How It Is Built

The construction maintains a tree whose nodes are contracted
groups (components) of vertices, starting with one component
containing everyone. Repeat n-1 times:

1. Pick a component X with at least two vertices, and two vertices
   s and t inside it.
2. Compute a minimum s-t cut in the graph where every other
   component is contracted to a single node.
3. Split X into the two sides of that cut, X1 and X2, joined by a
   tree edge weighted with the cut value.
4. Reattach each neighbouring component of X to whichever of X1 or
   X2 its vertices fell on in the cut.

Each step splits one component into two, so after n-1 max-flow
computations every component is a single vertex and the result is
the Gomory-Hu tree. For n = 4 that is 3 flow computations covering
all 6 pairs.

## Pitfalls and When to Use

- The graph must be undirected with non-negative capacities; there
  is no equivalent tree for directed graphs.
- The tree answers cut values and partitions, not paths: a
  minimum cut of 6 says nothing about any single route.
- The bottleneck edge on the tree path gives a minimum cut, but
  other minimum cuts may exist (as the tie above shows).
- Use it when many pair queries are expected — network reliability,
  clustering by connectivity, or as a preprocessing step — since
  one O(n) set of flow computations replaces O(n^2) pairwise runs.
- For a single pair, just run one max-flow; the tree is overkill.

## Key Takeaways

- A Gomory-Hu tree encodes all-pairs minimum cuts in one tree.
- Min s-t cut = minimum edge weight on the s-t path in the tree.
- Removing that edge yields an actual minimum-cut partition.
- Construction needs only n-1 max-flow computations, not n(n-1)/2.
- It works for undirected graphs only, and tree edges need not be
  graph edges.
