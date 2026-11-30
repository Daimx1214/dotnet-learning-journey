# Heavy-Light Decomposition (DSA)

Heavy-Light Decomposition (HLD) turns path queries on a tree into range queries on an array. The trick: split the tree into disjoint chains so that any root-to-leaf path crosses only O(log n) chains, then answer each chain segment with a segment tree or Fenwick tree. A path query costs O(log² n) — O(log n) chains times O(log n) per segment-tree query — and point updates cost the same.

## The Decomposition

For every node, its *heavy child* is the child with the largest subtree; all other children are *light*. Heavy edges link a node to its heavy child, forming chains; light edges connect chains together. A key fact makes the complexity work: walking from any node up to the root crosses at most O(log n) light edges, because each light edge at least doubles the subtree size you land in.

```text
Tree (subtree sizes in brackets):

        1 [7]
       / \
   2 [4]  3 [2]
  / \      \
4[1] 5[2]   6[1]
     /
   7[1]

Heavy edges: 1-2, 2-5, 5-7   (chain A: 1, 2, 5, 7)
             1-3, 3-6       (chain B: 3, 6)
Light edge:  4 is a light child of 2 (chain C: 4)
```

Two DFS passes build it. The first computes subtree sizes and picks each node's heavy child. The second walks down heavy paths first, assigning every node a `head` (the top node of its chain) and a `pos` (its index in a flattened array, where each chain occupies a contiguous block).

## Path Queries with a Segment Tree

With the decomposition, a query between nodes `u` and `v` climbs chain by chain: while the two nodes are on different chains, take the segment from the deeper chain's head up to the deeper node, then jump to the head's parent. Once both nodes are on the same chain, the answer is one segment between their positions.

```csharp
// Sum of values on the path u..v. seg is a segment tree over the pos[] array.
int QueryPath(int u, int v)
{
    int sum = 0;
    while (head[u] != head[v])
    {
        if (depth[head[u]] < depth[head[v]])
            (u, v) = (v, u); // u is on the deeper chain

        sum += seg.Query(pos[head[u]], pos[u]);
        u = parent[head[u]]; // jump above this chain
    }

    // Same chain now: one final segment.
    if (depth[u] > depth[v])
        (u, v) = (v, u);
    sum += seg.Query(pos[u], pos[v]);
    return sum;
}
```

Point updates are a single segment-tree update at `pos[node]`. The same climbing loop works for path maximum, path minimum, and path XOR — swap the segment tree's operation and you are done.

## Worked Example

Using the tree above, put node values `val[1..7] = 10, 20, 30, 40, 50, 60, 70` and query the path from 7 to 6:

- Chains: `head[7] = head[1] = 1` (chain A), `head[6] = head[3] = 3` (chain B).
- Different chains; `head[7]` (depth 0) is shallower than `head[6]` (depth 1), so swap: query chain B from `pos[3]` to `pos[6]`, giving 30 + 60 = 90, then jump to `parent[3] = 1`.
- Now `head[1] == head[7]`, same chain: query `pos[1]` to `pos[7]`, giving 10 + 20 + 50 + 70 = 150.
- Total: 90 + 150 = 240. Check by hand: path 7-5-2-1-3-6 = 70 + 50 + 20 + 10 + 30 + 60 = 240. ✓

## When to Use It

HLD is the tool when a problem asks for many path queries and point updates on a static tree: path sums, path maxima, subtree queries (a subtree is also a contiguous range in `pos[]` order), and lowest-common-ancestor queries as a side effect. The setup is heavier than a binary-lifting LCA table, so for queries that only need the LCA — or a static tree with no updates — binary lifting or an Euler tour with a sparse table is simpler. Reach for HLD when updates and path aggregates come together.

## Key takeaways

- HLD splits a tree into heavy chains; any root path crosses O(log n) chains.
- Flatten chains into one array (`pos[]`) and answer chain segments with a segment tree.
- Path queries climb chain by chain, costing O(log² n); point updates cost O(log n).
- The same pattern answers path sum, max, min, or XOR — only the segment-tree operation changes.
- Use HLD for dynamic path queries on trees; prefer binary lifting when the tree never changes.
