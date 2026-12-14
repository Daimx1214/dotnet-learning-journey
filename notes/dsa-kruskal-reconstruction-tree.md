# Kruskal Reconstruction Tree

The Kruskal reconstruction tree (also called the Kruskal rebuild tree) turns the merge history of Kruskal's algorithm into a binary tree. It answers minimax path queries — "what is the smallest possible value of the largest edge on a path between u and v?" — with a single LCA lookup, and it is a standard tool for offline connectivity-threshold problems.

## Construction

Run Kruskal's algorithm as usual, sorting edges by weight and merging components with DSU, but record every merge as a new tree node:

1. Start with the n original vertices as leaf nodes.
2. Process edges in increasing weight. When an edge of weight w connects two different components, create a **new internal node** with weight w, make the two components' current tree roots its children, and union the DSU sets so the new node represents the merged component.
3. Edges whose endpoints are already in the same component are skipped, exactly as in Kruskal.

```python
next_id = n + 1
for w, u, v in sorted(edges):
    ru, rv = find(u), find(v)
    if ru == rv:
        continue
    weight[next_id] = w
    children[next_id] = (tree_root[ru], tree_root[rv])
    union(ru, rv)
    tree_root[find(u)] = next_id
    next_id += 1
```

Each merge reduces the component count by one, so there are n-1 merges and the final tree has `2n - 1` nodes. Internal node weights are non-decreasing along any root-to-leaf path reversed (weights increase towards the root), because edges are processed in sorted order. The root's weight is the largest edge in the Minimum Spanning Tree.

## Why It Works: Minimax = LCA Weight

For any two original vertices u and v, consider their lowest common ancestor in the reconstruction tree. That ancestor was created by the exact merge that first put u and v into the same component, using an edge of weight w. Before that merge, no path using only edges of weight less than w connected u and v; after it, such a path exists using edges up to w. Therefore:

```
minimax edge weight between u and v  =  weight of LCA(u, v)
```

This equals the maximum edge weight on the path between u and v in the MST, which is the classic minimax property. With binary lifting, each query is O(log n) after O(m log m) preprocessing.

## Worked Example

Four vertices with edges: `1-2 (2)`, `3-4 (3)`, `2-3 (5)`, `1-4 (7)`, `1-3 (10)`. Processing in weight order:

- Edge `1-2 (2)`: different components → new node **5**, weight 2, children 1 and 2.
- Edge `3-4 (3)`: different components → new node **6**, weight 3, children 3 and 4.
- Edge `2-3 (5)`: components {1,2} and {3,4} → new node **7**, weight 5, children 5 and 6.
- Edges `1-4 (7)` and `1-3 (10)`: endpoints already connected, skipped.

The tree has `2*4 - 1 = 7` nodes, root 7 with weight 5. Query minimax between 1 and 4: LCA(1, 4) is node 7, weight **5**. Indeed the best path is 1-2-3-4 with largest edge 5, better than the direct edge of weight 7. Query between 1 and 2: LCA is node 5, weight 2, matching the direct edge. Query between 3 and 4: LCA is node 6, weight 3.

## Offline Alternative: Sort Queries by Threshold

If queries ask "are u and v connected using only edges of weight at most X?" (possibly with extra data per component, like component size or sum), an offline sweep is often simpler than building the tree: sort edges by weight, sort queries by X, and add edges to a DSU incrementally as the threshold grows, answering each query when all edges up to its X have been added. That is O((m + q) log n) and avoids LCA machinery. The reconstruction tree is preferable when queries are online, or when you need to walk up from a vertex to find the largest component reachable within a weight limit (binary lifting on ancestors while weight <= X, then answer from that subtree).

## Pitfalls

- Node count: arrays must be sized `2n`, not `n`; forgetting the internal nodes is the most common bug.
- DSU "representative" and tree node are different things: track, for each DSU set, the current reconstruction-tree root of that component.
- If the graph is disconnected, you get a forest; LCA is only defined within one tree, and vertices in different trees have no path at all.
- Equal-weight edges can merge in any order; the minimax answers are still correct, but the tree shape may differ between runs.

## Key Takeaways

- Each Kruskal merge creates a new internal node weighted by the merging edge, giving a binary tree with `2n - 1` nodes.
- The minimax edge weight between two vertices equals the weight of their LCA in this tree.
- Internal weights increase towards the root; the root weight is the MST's largest edge.
- For threshold-connectivity queries, sorting queries and sweeping a DSU is a simpler offline alternative.
