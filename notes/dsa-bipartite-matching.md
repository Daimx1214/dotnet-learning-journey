# Bipartite Matching (DSA)

A bipartite graph has its vertices split into two sets — say workers and jobs — with edges only between the sets, never inside one. A *matching* is a set of edges with no shared endpoints: no worker gets two jobs, no job gets two workers. The maximum matching pairs up as many vertices as possible, and it is the engine behind assignment problems everywhere: workers to tasks, students to projects, drivers to riders.

## Augmenting Paths: The Core Idea

Start with an empty matching and improve it one path at a time. An *augmenting path* starts and ends at unmatched vertices and alternates between edges outside the matching and edges inside it. Flip every edge along the path — matched edges become unmatched and vice versa — and the matching grows by exactly one.

```text
Workers: A, B, C        Jobs: 1, 2, 3
Edges: A-1, A-2, B-2, C-2, C-3

Start:  match A-1, C-2.  B is unmatched, job 3 is unmatched.
Path:   B - 2 - C - 3   (B unmatched, 2-3 is a matched edge, 3 unmatched)
Flip:   match B-2, C-3. Matching is now A-1, B-2, C-3 — size 3, maximum.
```

A matching is maximum exactly when no augmenting path exists. That is the whole theory: keep finding augmenting paths until there are none left.

## Kuhn's Algorithm

The simplest implementation tries to match each left vertex in turn, running a DFS that searches for an augmenting path and remembers which right vertices it has already visited in this attempt:

```csharp
// adj[u] = jobs worker u can do. matchR[v] = worker matched to job v, or -1.
bool TryKuhn(int u, List<int>[] adj, int[] matchR, bool[] seen)
{
    foreach (int v in adj[u])
    {
        if (seen[v]) continue;
        seen[v] = true;

        // Job v is free, or its worker can be reassigned elsewhere.
        if (matchR[v] == -1 || TryKuhn(matchR[v], adj, matchR, seen))
        {
            matchR[v] = u;
            return true;
        }
    }
    return false;
}

int MaxMatching(List<int>[] adj, int rightCount)
{
    int[] matchR = Enumerable.Repeat(-1, rightCount).ToArray();
    int size = 0;
    for (int u = 0; u < adj.Length; u++)
        if (TryKuhn(u, adj, matchR, new bool[rightCount]))
            size++;
    return size;
}
```

The `seen` array is reset for every worker — it stops the DFS from looping, not from revisiting a job in a later attempt. Complexity is O(V · E): each of the V left vertices runs a DFS that can cross every edge. For the small graphs in interviews and assignments that is fine.

## Hopcroft-Karp: The Faster Version

Kuhn's algorithm finds one augmenting path per DFS. Hopcroft-Karp finds many at once: a BFS from all free left vertices builds layers of shortest augmenting paths, then a DFS augments along all of them simultaneously. The running time drops to O(E · √V), which matters on graphs with tens of thousands of edges. The idea is identical — augmenting paths until none remain — only the batching changes. Implement Kuhn's first and understand it; reach for Hopcroft-Karp when the graph is large.

## Assignment Problems in Disguise

Many problems are bipartite matching wearing a costume. Scheduling exams into rooms where each exam fits certain rooms, assigning reviewers to papers with conflict constraints, placing rooks on a chessboard so none attack each other — all of these are "left set, right set, allowed edges, maximize pairs". A useful companion fact is König's theorem: in a bipartite graph, the size of the maximum matching equals the size of the minimum vertex cover, which turns "block every edge with the fewest vertices" into a matching problem too.

## Key takeaways

- A matching pairs left and right vertices with no shared endpoints; it is maximum when no augmenting path exists.
- Flipping an augmenting path (alternating unmatched/matched edges) grows the matching by exactly one.
- Kuhn's algorithm (DFS per left vertex, O(V · E)) is simple and correct for small graphs.
- Hopcroft-Karp (BFS layers + batch augmentation, O(E · √V)) is the fast version for large graphs.
- Assignment, scheduling, and placement problems are often bipartite matching in disguise; König's theorem links matching size to minimum vertex cover.
