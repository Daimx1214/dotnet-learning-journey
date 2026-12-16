# Hamiltonian Path: Backtracking and DP over Subsets

A Hamiltonian path visits every vertex of a graph exactly once. Unlike the
Eulerian path (every edge once, solvable in linear time), deciding whether a
Hamiltonian path exists is NP-complete — there is no known polynomial
algorithm, so exact solutions are exponential and only practical for modest
graph sizes. Two classic approaches cover most interview and contest needs:
backtracking search and dynamic programming over subsets.

## Backtracking Search

Grow a path one vertex at a time. At each step, try every unvisited neighbor
of the current end; if the path covers all vertices, record success; if no
neighbor works, undo the last choice and try the next.

```csharp
static bool Search(int current, int visitedCount)
{
    if (visitedCount == n) return true;
    foreach (int next in adjacency[current])
    {
        if (visited[next]) continue;
        visited[next] = true;
        path.Add(next);
        if (Search(next, visitedCount + 1)) return true;
        path.RemoveAt(path.Count - 1); // backtrack
        visited[next] = false;
    }
    return false;
}
```

Worst case this explores up to `n!` orderings, but pruning (dead ends are cut
early) makes it fast on sparse graphs. It also finds an actual path, not just
a yes/no answer, which is usually what you want.

## DP over Subsets (Held-Karp Style)

Represent a set of visited vertices as a bitmask. `dp[mask][v]` is true when
some Hamiltonian-style path visits exactly the vertices in `mask` and ends at
`v`. Transition: extend by one unvisited neighbor.

```csharp
// dp[mask, v]: reachable path covering mask, ending at v
for (int v = 0; v < n; v++) dp[1 << v, v] = true;

for (int mask = 0; mask < (1 << n); mask++)
    for (int v = 0; v < n; v++)
    {
        if (!dp[mask, v]) continue;
        foreach (int next in adjacency[v])
            if ((mask & (1 << next)) == 0)
                dp[mask | (1 << next), next] = true;
    }

bool exists = Enumerable.Range(0, n).Any(v => dp[(1 << n) - 1, v]);
```

There are `2^n` masks and `n` endpoints, and each state scans neighbors, so
time is `O(n^2 * 2^n)` and memory is `O(n * 2^n)`. For `n = 10` that is
`100 * 1024 = 102,400` state transitions — trivial. For `n = 20` it is
`400 * 1,048,576 ≈ 419 million`, which is borderline but feasible in seconds
in optimized code. Beyond about 25 vertices, memory alone kills the DP.

## Worked Example

Take a square with one diagonal: vertices 0–3, edges 0-1, 1-2, 2-3, 3-0, and
0-2. Counting all Hamiltonian paths by hand or by program gives 12:

```text
0 1 2 3    1 0 2 3    2 1 0 3    3 0 1 2
0 3 2 1    1 0 3 2    2 3 0 1    3 2 1 0
               1 2 0 3    2 0 1 3    3 2 0 1
               1 2 3 0
```

Sanity check: a plain 4-cycle (no diagonal) has 8 Hamiltonian paths
(4 starting points × 2 directions). The diagonal 0-2 adds 4 more that use it
in the middle (1-0-2-3, 3-2-0-1, 1-2-0-3, 3-0-2-1), giving 8 + 4 = 12.

## Counting Paths with DP

Replace the boolean with a count: `dp[mask][v]` = number of paths covering
`mask` and ending at `v`. The same transitions add counts instead of OR-ing.
The total is the sum over all endpoints of `dp[fullMask][v]`. For the graph
above this sum is 12, matching the enumeration — a good correctness check for
any implementation.

## Common Pitfalls

- Confusing Hamiltonian (vertices) with Eulerian (edges) paths.
- Forgetting that a Hamiltonian *cycle* additionally needs an edge back to
  the start; a path does not.
- Using `1 << n` with `n >= 31` in an `int`; the shift overflows silently.
- Running subset DP for large `n` and exhausting memory: `n = 30` needs
  about `30 * 2^30 ≈ 32 billion` states.
- In backtracking, forgetting to unmark `visited` when unwinding.

## Key Takeaways

- Hamiltonian path is NP-complete; exact methods are exponential.
- Backtracking prunes well on sparse graphs and returns a concrete path.
- Subset DP runs in `O(n^2 * 2^n)` time and `O(n * 2^n)` memory.
- The same DP counts paths by summing instead of OR-ing.
- Practical exact limit is roughly 20–25 vertices.
