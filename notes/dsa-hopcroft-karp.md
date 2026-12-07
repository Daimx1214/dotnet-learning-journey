# Hopcroft-Karp Algorithm

A naive augmenting-path matcher for bipartite graphs runs one DFS
per augment, giving O(V · E) time. Hopcroft-Karp speeds this up by
finding a **maximal set of shortest augmenting paths in each phase**:
a BFS builds distance layers from all free vertices on the left,
then DFS finds vertex-disjoint shortest augmenting paths. The
number of phases is O(sqrt(V)), so the total time is
**O(E · sqrt(V))**.

## The Setup

The graph is bipartite: left side `U`, right side `V`, edges only
between the two sides. A **matching** is a set of edges with no
shared endpoints. An **augmenting path** starts and ends at free
(unmatched) vertices and alternates between non-matching and
matching edges; flipping its edges grows the matching by one.

## BFS Layering, Then DFS

Each phase has two steps:

1. **BFS** from every free vertex in `U`, following non-matching
   edges from `U` to `V` and matching edges from `V` back to `U`.
   This assigns each vertex a layer (distance from a free vertex)
   and finds the length of the shortest augmenting path.
2. **DFS** from each free vertex in `U`, only following edges that
   go to the next layer, to collect a maximal set of
   vertex-disjoint shortest augmenting paths. All of them are
   applied at once.

Because every phase increases the shortest augmenting path length,
and the length can grow at most sqrt(V) times before the matching
is within sqrt(V) of optimal, the number of phases is O(sqrt(V)).
Each phase costs O(E).

```csharp
// pairU[u] = matched v, or -1. pairV[v] = matched u, or -1.
// dist[u] = BFS layer of u (distance from a free vertex).
static bool Bfs(int[] pairU, int[] pairV, int[] dist, List<int>[] adj)
{
    var q = new Queue<int>();
    for (int u = 0; u < pairU.Length; u++)
    {
        if (pairU[u] == -1) { dist[u] = 0; q.Enqueue(u); }
        else dist[u] = -1;
    }

    bool foundFree = false;
    while (q.Count > 0)
    {
        int u = q.Dequeue();
        foreach (int v in adj[u])
        {
            int pu = pairV[v];
            if (pu != -1 && dist[pu] == -1)
            {
                dist[pu] = dist[u] + 1;
                q.Enqueue(pu);
            }
            if (pu == -1) foundFree = true; // reached a free v
        }
    }
    return foundFree;
}

static bool Dfs(int u, int[] pairU, int[] pairV, int[] dist, List<int>[] adj)
{
    foreach (int v in adj[u])
    {
        int pu = pairV[v];
        if (pu == -1 || (dist[pu] == dist[u] + 1 && Dfs(pu, pairU, pairV, dist, adj)))
        {
            pairU[u] = v;
            pairV[v] = u;
            return true;
        }
    }
    dist[u] = -1; // dead end in this phase; prune it
    return false;
}

static int HopcroftKarp(List<int>[] adj, int rightCount)
{
    int n = adj.Length;
    var pairU = Enumerable.Repeat(-1, n).ToArray();
    var pairV = Enumerable.Repeat(-1, rightCount).ToArray();
    var dist = new int[n];
    int matching = 0;

    while (Bfs(pairU, pairV, dist, adj))
        for (int u = 0; u < n; u++)
            if (pairU[u] == -1 && Dfs(u, pairU, pairV, dist, adj))
                matching++;

    return matching;
}
```

## Worked Example

Left side `U = {A, B, C}`, right side `V = {x, y, z}` with edges
`A-x, A-y, B-y, C-y, C-z`.

- Phase 1: BFS from free `A, B, C` finds augmenting paths of
  length 1, e.g. `A-x`, `B-y`, `C-z`. All three are applied at
  once, giving the matching `{A-x, B-y, C-z}`.
- Phase 2: BFS finds no free vertex on the right reachable from a
  free vertex on the left — there are no free vertices left at
  all. The algorithm stops.

The maximum matching has size **3**, a perfect matching. Note that
a greedy single-path matcher could have picked `A-y` first and
then been stuck at size 2 unless it later found the augmenting
path `B-y, A-x` — Hopcroft-Karp's phase structure finds such
rearrangements systematically instead of by luck.

## When to Use It

- Maximum bipartite matching: assigning workers to jobs, students
  to projects, or any two-sided assignment with no weights.
- Bipartite vertex cover (König's theorem: min vertex cover size
  equals max matching size) and maximum independent set.
- Checking whether a perfect matching exists (Hall's condition in
  algorithmic form).

## Trade-Offs

- For small or sparse graphs, the simple Kuhn's algorithm
  (one DFS per vertex, O(V · E)) is shorter to write and often fast
  enough; Hopcroft-Karp wins on dense graphs.
- It only handles unweighted bipartite graphs. For weighted
  matching, use the Hungarian algorithm; for general (non-bipartite)
  graphs, use Edmonds' blossom algorithm.

## Key Takeaways

- Hopcroft-Karp finds a maximal set of shortest augmenting paths
  per phase, giving O(E · sqrt(V)) time.
- BFS layers the graph by distance from free left vertices; DFS
  then only follows edges that go one layer deeper.
- The number of phases is O(sqrt(V)) because the shortest
  augmenting path length grows each phase.
- On `U = {A, B, C}`, `V = {x, y, z}` with edges `A-x, A-y, B-y,
  C-y, C-z`, the maximum matching is size 3: `{A-x, B-y, C-z}`.
- It solves unweighted bipartite matching; weighted or general
  graphs need different algorithms.
