// Hamiltonian path examples: backtracking search + DP-over-subsets counting.
// Graph: a square 0-1-2-3-0 plus the diagonal 0-2.
// Hand-verified: this graph has exactly 12 Hamiltonian paths
// (8 around the cycle + 4 that use the diagonal in the middle).

using System;
using System.Collections.Generic;

class HamiltonianPathExamples
{
    static readonly List<int>[] Adjacency =
    {
        new() { 1, 3, 2 }, // 0 connects to 1, 3, and 2 (diagonal)
        new() { 0, 2 },    // 1
        new() { 1, 3, 0 }, // 2
        new() { 2, 0 },    // 3
    };

    static readonly int N = Adjacency.Length;

    static void Main()
    {
        // 1) Backtracking: find one Hamiltonian path starting at vertex 0.
        var visited = new bool[N];
        var path = new List<int> { 0 };
        visited[0] = true;
        bool found = Search(0, path, visited);
        Console.WriteLine($"Path from 0 found: {found}");
        Console.WriteLine($"Path: {string.Join(" -> ", path)}");

        // 2) Backtracking: enumerate and count every Hamiltonian path.
        int backtrackingCount = 0;
        for (int start = 0; start < N; start++)
        {
            var seen = new bool[N];
            seen[start] = true;
            backtrackingCount += CountFrom(start, 1, seen);
        }
        Console.WriteLine($"Total paths (backtracking): {backtrackingCount}");

        // 3) DP over subsets: dp[mask, v] = number of paths that visit
        //    exactly the vertices in mask and end at v.
        int fullMask = (1 << N) - 1;
        var dp = new long[1 << N, N];
        for (int v = 0; v < N; v++)
            dp[1 << v, v] = 1;

        for (int mask = 0; mask <= fullMask; mask++)
        {
            for (int v = 0; v < N; v++)
            {
                if (dp[mask, v] == 0 || (mask & (1 << v)) == 0)
                    continue;
                foreach (int next in Adjacency[v])
                {
                    if ((mask & (1 << next)) == 0)
                        dp[mask | (1 << next), next] += dp[mask, v];
                }
            }
        }

        long dpCount = 0;
        for (int v = 0; v < N; v++)
            dpCount += dp[fullMask, v];
        Console.WriteLine($"Total paths (subset DP): {dpCount}");

        // Expected output:
        // Path from 0 found: True
        // Path: 0 -> 1 -> 2 -> 3
        // Total paths (backtracking): 12
        // Total paths (subset DP): 12
    }

    // Depth-first search that stops at the first complete path.
    static bool Search(int current, List<int> path, bool[] visited)
    {
        if (path.Count == N)
            return true;

        foreach (int next in Adjacency[current])
        {
            if (visited[next])
                continue;
            visited[next] = true;
            path.Add(next);
            if (Search(next, path, visited))
                return true;
            path.RemoveAt(path.Count - 1); // backtrack
            visited[next] = false;
        }
        return false;
    }

    // Counts completions of a partial path of length visitedCount.
    static int CountFrom(int current, int visitedCount, bool[] visited)
    {
        if (visitedCount == N)
            return 1;

        int total = 0;
        foreach (int next in Adjacency[current])
        {
            if (visited[next])
                continue;
            visited[next] = true;
            total += CountFrom(next, visitedCount + 1, visited);
            visited[next] = false;
        }
        return total;
    }
}
