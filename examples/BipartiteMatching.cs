using System;
using System.Collections.Generic;
using System.Linq;

// Maximum bipartite matching with Kuhn's algorithm.
//
// A bipartite graph splits vertices into two sets (here: workers and jobs)
// with edges only between the sets. A matching pairs workers to jobs so no
// worker or job is used twice. Kuhn's algorithm matches each worker in turn:
// a depth-first search looks for an augmenting path — if the job is free,
// take it; if it is taken, try to reassign its current worker elsewhere.
// A matching is maximum exactly when no augmenting path exists.
//
// Complexity: O(V * E) — one DFS per left vertex. For large graphs the
// faster Hopcroft-Karp algorithm (O(E * sqrt(V))) finds many augmenting
// paths at once with a BFS layering step, but the idea is identical.
//
// Worked example (hand-verified):
//   Workers: Alice, Bob, Carol.  Jobs: Design, Code, Test.
//   Alice can do Design, Code.  Bob can do Code.  Carol can do Code, Test.
//   Maximum matching has size 3: Alice-Design, Bob-Code, Carol-Test.
//   It is maximum because all 3 workers are matched — it cannot be larger.
public static class Program
{
    // adj[u] = jobs worker u can do. matchR[v] = worker matched to job v, or -1.
    private static bool TryKuhn(int u, List<int>[] adj, int[] matchR, bool[] seen)
    {
        foreach (int v in adj[u])
        {
            if (seen[v])
                continue;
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

    // Returns the size of the maximum matching; matchR[v] holds the worker
    // matched to job v (-1 if unmatched).
    private static int MaxMatching(List<int>[] adj, int jobCount, out int[] matchR)
    {
        matchR = Enumerable.Repeat(-1, jobCount).ToArray();
        int size = 0;
        for (int u = 0; u < adj.Length; u++)
        {
            if (TryKuhn(u, adj, matchR, new bool[jobCount]))
                size++;
        }
        return size;
    }

    public static void Main()
    {
        string[] workers = { "Alice", "Bob", "Carol" };
        string[] jobs = { "Design", "Code", "Test" };

        // adj[u] lists the jobs worker u can do.
        var adj = new List<int>[]
        {
            new() { 0, 1 }, // Alice: Design, Code
            new() { 1 },    // Bob:   Code
            new() { 1, 2 }, // Carol: Code, Test
        };

        int size = MaxMatching(adj, jobs.Length, out int[] matchR);

        Console.WriteLine($"Maximum matching size: {size}"); // 3
        Console.WriteLine("Matching pairs:");
        for (int v = 0; v < jobs.Length; v++)
        {
            if (matchR[v] != -1)
                Console.WriteLine($"  {workers[matchR[v]]} -> {jobs[v]}");
        }
        // Alice -> Design, Bob -> Code, Carol -> Test (in job order)
    }
}
