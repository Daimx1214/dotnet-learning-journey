# Centroid Decomposition

Centroid decomposition is a divide-and-conquer technique for answering queries on trees. It repeatedly splits a tree at its **centroid** — the node whose removal leaves no component larger than half the tree — and recurses on the resulting components, building a balanced **centroid tree** of height O(log n).

## What Is a Centroid?

For a tree with `n` nodes, a node `c` is a centroid if every connected component of the tree after removing `c` has at most `n / 2` nodes. Every tree has at least one centroid, and at most two (in which case they are adjacent).

```csharp
// A path 1-2-3-4-5-6-7 has 7 nodes, so n / 2 = 3 (integer division).
// Removing node 4 leaves [1,2,3] and [5,6,7] — each of size 3 <= 3.
// Node 4 is the centroid. Node 3 is not: removing it leaves [4,5,6,7], size 4 > 3.
```

## Finding a Centroid

Finding a centroid takes two passes over the tree:

1. Compute subtree sizes with a DFS from an arbitrary root.
2. Walk down from the root, always moving to the child whose subtree is larger than `n / 2`, until no such child exists. That node is the centroid.

```csharp
public static int FindCentroid(List<int>[] adj, int start, int n)
{
    // Pass 1: subtree sizes via iterative DFS.
    var parent = new Dictionary<int, int>();
    var order = new List<int>();
    var stack = new Stack<int>();
    stack.Push(start);
    parent[start] = -1;
    while (stack.Count > 0)
    {
        int u = stack.Pop();
        order.Add(u);
        foreach (int v in adj[u])
        {
            if (v != parent[u] && !parent.ContainsKey(v))
            {
                parent[v] = u;
                stack.Push(v);
            }
        }
    }

    var size = new Dictionary<int, int>();
    for (int i = order.Count - 1; i >= 0; i--)
    {
        int u = order[i];
        size[u] = 1;
        foreach (int v in adj[u])
            if (parent.TryGetValue(v, out int p) && p == u)
                size[u] += size[v];
    }

    // Pass 2: walk down while a child subtree exceeds n / 2.
    int centroid = start;
    while (true)
    {
        bool moved = false;
        foreach (int v in adj[centroid])
        {
            if (parent.TryGetValue(v, out int p) && p == centroid && size[v] > n / 2)
            {
                centroid = v;
                moved = true;
                break;
            }
        }
        // The "up" part (rest of the tree) also counts as a component.
        if (!moved && n - size[centroid] > n / 2 && parent[centroid] != -1)
        {
            centroid = parent[centroid];
            moved = true;
        }
        if (!moved) return centroid;
    }
}
```

The key invariant is that a node is a centroid exactly when its largest part — the biggest child subtree, or the rest of the tree above it — is at most `n / 2`.

## Build Steps

```text
Decompose(component):
    c = FindCentroid(component)
    mark c as processed (removed from further decomposition)
    for each unprocessed neighbour subtree of c:
        Decompose(that subtree)
```

Because each level removes centroids, the recursion depth is O(log n) and the total work is O(n log n). The parent pointers from this process form the **centroid tree**: the centroid of the whole tree is its root, and the centroid of each component is a child of the centroid that split it off.

## Worked Example: Path of 7 Nodes

Tree: `1 - 2 - 3 - 4 - 5 - 6 - 7`.

- Whole tree, n = 7. Centroid is **4** (removing it leaves components of size 3 and 3, both <= 3).
- Recurse on `[1, 2, 3]`, n = 3. Centroid is **2** (removing it leaves sizes 1 and 1, both <= 1).
- Recurse on `[5, 6, 7]`, n = 3. Centroid is **6** (same reasoning).
- Recurse on singletons `[1]`, `[3]`, `[5]`, `[7]` — each is its own centroid.

Centroid tree:

```text
        4
       / \
      2   6
     / \ / \
    1  3 5  7
```

Height is 3, not 7 — the centroid tree is balanced even though the original tree is a line.

## Query Example: Count Pairs with Distance <= K

A classic use: count pairs of nodes whose distance is at most `K`. For each centroid `c`, count pairs whose path passes through `c` by combining distance lists from its subtrees, then recurse into the subtrees. Distances inside one subtree are counted when that subtree is processed, so pairs are never double counted.

```csharp
// Sketch: count pairs through centroid c with distance <= k.
// For each child subtree, collect distances from c into that subtree,
// count how many existing distances d satisfy d + dist <= k (sorted + two pointers),
// then merge the new distances into the accumulated list.
public static long CountPairsThroughCentroid(int centroid, List<int>[] adj, int k)
{
    var all = new List<int> { 0 }; // distance from centroid to itself
    long pairs = 0;
    foreach (int neighbour in adj[centroid])
    {
        if (IsProcessed(neighbour)) continue;
        var dists = CollectDistances(neighbour, centroid, 1, adj);
        dists.Sort();
        // Two-pointer count against the accumulated distances.
        int j = all.Count - 1;
        foreach (int d in dists)
        {
            while (j >= 0 && all[j] + d > k) j--;
            pairs += j + 1;
        }
        all.AddRange(dists);
        all.Sort();
    }
    return pairs;
}
```

## Complexity

| Operation | Cost |
|---|---|
| Find one centroid | O(size of component) |
| Full decomposition | O(n log n) |
| Height of centroid tree | O(log n) |
| Distance query via centroid ancestors | O(log n) per node |
| Count pairs with distance <= K | O(n log n) |

## When to Use It

- Path queries on a static tree: counting pairs, k-th nearest marked node, distance sums.
- Dynamic problems where nodes are activated/deactivated and you need the nearest active node — walk up the centroid tree, O(log n) ancestors each.
- Any problem where a tree DP would be O(n) per query but centroid decomposition gives O(log n).

## Key Takeaways

- A centroid is a node whose removal leaves no component larger than n / 2; every tree has one.
- Finding a centroid costs two passes: subtree sizes, then a walk down while a child subtree exceeds n / 2.
- Decomposing recursively builds a balanced centroid tree of height O(log n), in O(n log n) total time.
- The path 1-2-3-4-5-6-7 decomposes to centroid 4, then 2 and 6 — the centroid tree is balanced even for a line.
- Pair-counting queries combine per-subtree distance lists at each centroid so no pair is counted twice.
- Centroid decomposition turns O(n) tree path queries into O(log n) work by climbing centroid ancestors.
