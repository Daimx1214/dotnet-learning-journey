# Community Detection with the Louvain Method

Community detection finds groups of nodes that are densely connected internally and sparsely connected to the rest of the graph, such as clusters in a social or citation network. The Louvain method is the most widely used algorithm for this because it is fast on large graphs and needs no preset number of communities. It works by greedily optimizing modularity, a score comparing edges inside communities against what random chance would predict.

## How It Works

- Modularity Q = (1/2m) * sum over node pairs in the same community of [A_ij - k_i*k_j/(2m)], where m is the total edge count, A_ij is 1 if i and j are connected, and k_i is the degree of node i.
- The term k_i*k_j/(2m) is the expected edge weight between i and j in a random graph with the same degrees, so Q rewards communities with more internal edges than chance.
- Louvain starts with every node in its own community.
- In phase one, each node is moved into the neighboring community that gives the largest modularity gain, repeating passes until no move improves Q.
- In phase two, communities are aggregated into supernodes, with internal edges becoming self-loops, and phase one repeats on the smaller graph.
- The algorithm stops when modularity no longer increases, and the hierarchy of partitions from each level is available.
- A resolution parameter can scale the null-model term to find larger or smaller communities.

## Worked Example

Consider 6 nodes forming two triangles, {0,1,2} and {3,4,5}, joined by a single bridge edge 2-3. The graph has m = 7 edges and degrees [2, 2, 3, 3, 2, 2]. Evaluating modularity for three partitions:

- Two triangles as separate communities: Q = 0.3571.
- All 6 nodes in one community: Q = 0.0000, exactly the random baseline by construction.
- Every node alone: Q = -0.1735, worse than random because all 7 edges fall between communities.

Louvain's greedy moves would discover the two-triangle partition with Q = 0.3571, since moving any node across the bridge merges it into a group where it has only one edge instead of two. Values of Q above roughly 0.3 are often read as meaningful community structure, though the right threshold depends on the graph.

## Code Sketch

```csharp
// Modularity of a partition for an undirected unweighted graph.
static double Modularity(int n, List<(int U, int V)> edges, int[] part)
{
    int m = edges.Count;
    var deg = new int[n];
    var adj = new bool[n, n];
    foreach (var (u, v) in edges)
    {
        deg[u]++; deg[v]++;
        adj[u, v] = adj[v, u] = true;
    }
    double q = 0;
    for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
            if (part[i] == part[j])
                q += (adj[i, j] ? 1 : 0) - (double)deg[i] * deg[j] / (2 * m);
    return q / (2 * m);
}
// Two triangles + bridge, partition [0,0,0,1,1,1] -> Q = 0.3571
```

- Resolution limit: modularity optimization can merge small but real communities in large graphs; tune the resolution parameter if community size matters.
- Louvain is order-dependent and can return slightly different partitions across runs; run it several times or fix the node order for reproducibility.
- The later Leiden algorithm fixes a Louvain flaw where communities can become internally disconnected.

## Key Takeaways

- Modularity measures internal edge density against a degree-preserving random baseline; Q near 0 means no structure.
- Louvain alternates local node moves with community aggregation, optimizing Q greedily at each level.
- In the example, the natural two-triangle partition scores Q = 0.3571 versus 0 for one big community.
- Watch the resolution limit and run-to-run variability when interpreting results.
