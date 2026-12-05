# Tree Dynamic Programming

Tree DP solves a problem by rooting the tree somewhere and combining
answers from children into answers for their parent. Each node is
processed once, after its children, so the whole algorithm is O(n).
The two patterns that appear everywhere are **diameter** (longest path)
and **maximum path sum** — both are the same idea with different
combine rules.

## The Rooted-Tree Setup

Pick any node as the root (usually 1). Every other node then has exactly
one parent and a set of children. A DP value at a node depends only on
its subtree, so a single post-order DFS computes everything.

```csharp
// Adjacency list: children of each node after rooting at 1.
List<int>[] children = BuildChildren(adj, root: 1);

long Dfs(int u)
{
    long best = /* value from children */;
    foreach (int v in children[u])
    {
        long child = Dfs(v);
        best = Combine(best, child);
    }
    return best;
}
```

The combine step is where the problem lives. Two rules of thumb: a
value that is **passed up** to the parent describes a path starting at
this node and going down into one subtree; a value that is **recorded**
at this node can pass through it, combining two child subtrees.

## Diameter: Longest Path in the Tree

The diameter is the longest path between any two nodes. For a node `u`,
the longest downward path `height[u]` is the max over children of
`w(u, v) + height[v]`. The best path **through** `u` combines its two
largest downward heights — and the answer is the max of that over all
nodes.

```csharp
long diameter = 0;

long Height(int u)
{
    long best1 = 0, best2 = 0; // two largest child heights
    foreach (var (v, w) in adj[u])
    {
        if (v == parent[u]) continue;
        long h = w + Height(v);
        if (h > best1) { best2 = best1; best1 = h; }
        else if (h > best2) { best2 = h; }
    }
    diameter = Math.Max(diameter, best1 + best2);
    return best1;
}
```

A path through `u` needs two branches, so both `best1` and `best2`
matter; a path that only goes down through `u` needs just `best1`.
Edge weights work the same way — add `w` when crossing each edge.

## Maximum Path Sum: Node Values Instead of Edges

The same skeleton with node values: `down[u]` is the best path sum
starting at `u` and going down into one subtree (or stopping at `u`).
A negative child contribution is dropped — starting fresh at `u` is
better than extending into a losing subtree.

```csharp
long bestOverall = long.MinValue;

long Down(int u)
{
    long best1 = 0, best2 = 0; // two largest positive child contributions
    foreach (int v in children[u])
    {
        long d = Down(v);
        if (d > best1) { best2 = best1; best1 = d; }
        else if (d > best2) { best2 = d; }
    }
    best1 = Math.Max(0, best1);
    best2 = Math.Max(0, best2);
    bestOverall = Math.Max(bestOverall, value[u] + best1 + best2);
    return value[u] + best1;
}
```

The `Math.Max(0, ...)` is the whole trick: a child whose best downward
path is negative contributes nothing. If every value is negative, the
answer is the single largest value — the path of one node — because
`value[u] + 0 + 0` is still considered at every node.

## Rerooting: When Every Node Is the Root

Some problems ask for an answer **for every node** — for example, the
sum of distances from each node to all others. Computing the DP once
per root would be O(n²). Rerooting does it in two passes: first compute
subtree answers bottom-up, then push the parent's answer down, adjusting
for the edge that changes sides.

```csharp
// Pass 1 (bottom-up): size[u] and downSum[u] = sum of distances
// from u to nodes in its subtree.
//   downSum[u] = sum over children v of (downSum[v] + size[v])
// Pass 2 (top-down): ans[u] is the answer for u as root.
//   ans[child] = ans[u] + (n - 2 * size[child])
// Moving the root across edge u-child: size[child] nodes get 1 closer,
// the other n - size[child] nodes get 1 farther.
```

The re-root formula is the pattern to remember: when the root moves
across an edge, every node on one side changes distance by exactly the
edge weight, so the correction is a single multiplication, not a
recomputation. The same two-pass shape solves "maximum path sum starting
at each node", "farthest node from each node", and similar problems.

## Worked Example: One Tree, Both Answers

Tree (edge weights in brackets), rooted at 1:

```text
        1 (-2)
       / \
   (3)/   \(2)
     2 (5)   3 (3)
    / \     / \
(4)4   5 (1)6   7
  (-1)  (4) (2) (-3)
```

**Diameter (edge-weighted).** Heights from the leaves up:

| Node | height (longest downward path) |
|------|-------------------------------|
| 4 | 0 |
| 5 | 0 |
| 2 | max(4 + 0, 1 + 0) = 4 |
| 6 | 0 |
| 7 | 0 |
| 3 | max(5 + 0, 2 + 0) = 5 |
| 1 | max(3 + 4, 2 + 5) = 7 |

Path through node 1: (3 + 4) + (2 + 5) = 7 + 7 = **14** (nodes
4 → 2 → 1 → 3 → 6: 4 + 3 + 2 + 5 = 14). Through node 2: 4 + 1 = 5;
through node 3: 5 + 2 = 7. **Diameter = 14**, verified by checking
every pair of nodes.

**Maximum path sum (node values in brackets).** Down values:

| Node | down (best path starting here, going down) |
|------|-------------------------------------------|
| 4 | -1 |
| 5 | 4 |
| 2 | 5 + max(0, -1, 4) = 9 |
| 6 | 2 |
| 7 | -3 |
| 3 | 3 + max(0, 2, -3) = 5 |
| 1 | -2 + max(0, 9, 5) = 7 |

Best path through node 1: -2 + 9 + 5 = **12** (nodes 5 → 2 → 1 → 3 → 6:
4 + 5 - 2 + 3 + 2 = 12). Through node 2: 5 - 1 + 4 = 8; through node 3:
3 + 2 - 3 = 2. **Maximum path sum = 12**, verified by enumerating all
node pairs.

## Key Takeaways

- Root the tree, process children before parents: one post-order DFS
  gives every subtree answer in O(n).
- Pass up the best path that starts at this node and goes down one side;
  record the best path that passes through this node using the two
  largest child contributions.
- Diameter combines the two largest downward heights at each node and
  takes the maximum over all nodes.
- For maximum path sum, clamp negative child contributions to 0 — never
  extend into a subtree that makes the sum worse.
- Rerooting answers "for every node" questions in two passes: subtree
  answers bottom-up, then push the parent's answer down with a
  correction of `n - 2 * size[child]` per edge.
- In the worked tree the diameter is **14** (4-2-1-3-6) and the maximum
  path sum is **12** (5-2-1-3-6) — both verified by brute force.
