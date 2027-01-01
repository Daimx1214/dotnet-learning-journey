# Graph Neural Networks

Graph neural networks (GNNs) learn representations for nodes, edges, or whole graphs by repeatedly mixing each node's features with its neighbors' features. They fit data that is naturally relational: social networks, molecules, citation graphs, and recommender interaction graphs. The core operation, message passing, is simple enough to implement by hand, and most GNN variants differ only in how messages are aggregated and normalized.

## How It Works

- Start with a feature vector h_v for every node v, plus the graph structure (who connects to whom).
- In each layer, every node sends a message to its neighbors, usually a transformed copy of its current vector.
- Aggregate incoming messages with a permutation-invariant function: mean, sum, max, or attention-weighted sum (GAT).
- Combine the aggregated message with the node's own vector (concatenation in GraphSAGE, addition in GCN) and apply a learned weight matrix plus a nonlinearity such as ReLU.
- GCN normalizes by node degree, weighting neighbor u's contribution to v by 1 / sqrt(deg(v) * deg(u)), with self-loops added so a node keeps its own features.
- Stacking L layers lets information travel L hops, but too many layers cause oversmoothing, where all node vectors converge to near-identical values.
- Train end-to-end with labels on some nodes (semi-supervised node classification) or on whole graphs, using backpropagation through the aggregation.

## Worked Example

Consider node A with features [2, 0], connected to B = [0, 2] and C = [2, 2]. A plain mean of the neighbors is [(0+2)/2, (2+2)/2] = [1, 2]. For a GCN layer with self-loops, degrees are deg(A) = 3, deg(B) = 2, deg(C) = 2, so the weights are 1/3 = 0.333 for A itself and 1/sqrt(6) = 0.408 for each neighbor. The aggregated vector is h_A = 0.333*[2,0] + 0.408*[0,2] + 0.408*[2,2] = [1.483, 1.633]. Applying a weight matrix that maps [x, y] to [x, 0.5x + y] gives [1.483, 2.375] after ReLU (both entries are already positive).

## Code Sketch

```csharp
// One GCN aggregation step for node v (neighbors include v via self-loop)
double[] Aggregate(int v, int[][] neighbors, double[][] h, int[] degree)
{
    var result = new double[h[v].Length];
    foreach (int u in neighbors[v])
    {
        double w = 1.0 / Math.Sqrt((double)degree[v] * degree[u]);
        for (int f = 0; f < result.Length; f++)
            result[f] += w * h[u][f];
    }
    return result; // for A above: approx [1.483, 1.633]
}
```

- Neighbor sampling (GraphSAGE, PinSAGE) caps how many neighbors are aggregated per layer, which keeps training feasible on huge graphs but adds variance.
- Watch for data leakage in recommender graphs: if test interactions are edges in the training graph, the model has already seen the answer.

## Key Takeaways

- Message passing = send, aggregate, combine, transform; variants differ in the aggregation and normalization details.
- Degree normalization stops high-degree nodes from dominating every representation.
- Depth trades receptive field against oversmoothing; 2-3 layers is a common sweet spot.
- GNNs shine when relationships carry signal that flat feature tables throw away.
