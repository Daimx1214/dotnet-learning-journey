# Held-Karp Algorithm for TSP

The traveling salesman problem (TSP) asks for the shortest tour that visits
every city exactly once and returns to the start. Brute force tries all
(n-1)! orderings, which dies around n = 12. The Held-Karp algorithm, from
1962, uses dynamic programming over subsets to solve TSP exactly in
O(n^2 2^n) time: still exponential, but it pushes exact solutions to roughly
n = 25-30 cities and remains the benchmark exact method taught for TSP.

## How It Works

Fix city 0 as the start. For every subset S of the other cities and every
endpoint j in S, define C(S, j) as the cheapest path that starts at 0, visits
exactly the cities in S, and ends at j. The recurrence peels off the last
step: C(S, j) = min over i in S, i != j of C(S - {j}, i) + dist(i, j), with
base case C({j}, j) = dist(0, j). The answer closes the tour:
min over j of C(all, j) + dist(j, 0). Subsets are stored as bitmasks, and
keeping a parent pointer per state reconstructs the tour itself. The key
insight is that only the visited set and current endpoint matter, not the
order in which the set was visited.

## Worked Example

Four cities 0, 1, 2, 3 with distances: 0-1 = 10, 0-2 = 15, 0-3 = 20,
1-2 = 35, 1-3 = 25, 2-3 = 30.

- Size 1: C({1},1) = 10, C({2},2) = 15, C({3},3) = 20.
- Size 2: C({1,3},3) = C({1},1) + 25 = 35; C({1,3},1) = 20 + 25 = 45;
  C({1,2},2) = 10 + 35 = 45; C({1,2},1) = 15 + 35 = 50;
  C({2,3},3) = 15 + 30 = 45; C({2,3},2) = 20 + 30 = 50.
- Size 3: C({1,2,3},2) = min(C({1,3},1) + 35, C({1,3},3) + 30)
  = min(80, 65) = 65. Similarly C({1,2,3},1) = min(50 + 35, 45 + 25) = 70
  and C({1,2,3},3) = min(50 + 25, 45 + 30) = 75.
- Close the tour: min(65 + 15, 70 + 10, 75 + 20) = 80.

Optimal tour cost 80, achieved by 0 -> 1 -> 3 -> 2 -> 0
(10 + 25 + 30 + 15 = 80). Brute force would check 3! = 6 tours here; the DP
already wins by reusing shared subpaths, and the gap grows factorially.

```csharp
static int HeldKarp(int[,] dist) // dist[i, j], start city 0
{
    int n = dist.GetLength(0);
    int subsets = 1 << (n - 1); // subsets of cities 1..n-1
    var c = new int[subsets, n];
    for (int s = 0; s < subsets; s++)
        for (int j = 0; j < n; j++) c[s, j] = int.MaxValue;
    for (int j = 1; j < n; j++) c[1 << (j - 1), j] = dist[0, j];
    for (int s = 1; s < subsets; s++)
        for (int j = 1; j < n; j++)
        {
            if ((s & (1 << (j - 1))) == 0 || c[s, j] == int.MaxValue) continue;
            for (int k = 1; k < n; k++) // extend path ending at j to city k
            {
                if ((s & (1 << (k - 1))) != 0) continue;
                int next = s | (1 << (k - 1));
                c[next, k] = Math.Min(c[next, k], c[s, j] + dist[j, k]);
            }
        }
    int full = subsets - 1, answer = int.MaxValue;
    for (int j = 1; j < n; j++)
        answer = Math.Min(answer, c[full, j] + dist[j, 0]);
    return answer; // 80 for the example distances
}
```

## Complexity and Pitfalls

There are about n 2^n states and each expands to n successors, giving
O(n^2 2^n) time and O(n 2^n) memory; memory usually bites first (n = 25
needs roughly 25 x 2^24 states). Overflow is a real risk when adding to
int.MaxValue sentinels, so guard unreachable states as in the code. Held-Karp
needs no triangle inequality and works for asymmetric distances, unlike many
approximation schemes. For larger instances, switch to heuristics or
approximations: nearest neighbor plus 2-opt local search, Christofides'
1.5-approximation for metric TSP, or branch-and-bound solvers such as
Concorde for exact answers at scale.

## Key Takeaways

- DP state C(S, j): cheapest path from city 0 visiting set S and ending at j,
  stored with bitmasks.
- Runs in O(n^2 2^n) time and O(n 2^n) memory, far beyond (n-1)! brute force.
- The 4-city example gives optimal tour 0-1-3-2-0 with cost 80.
- Memory limits exact Held-Karp to about 25-30 cities; beyond that use
  heuristics, approximation, or branch-and-bound.
