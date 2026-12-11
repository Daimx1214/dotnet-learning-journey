// Dial's algorithm: Dijkstra with distance buckets instead of a heap.
// Valid because all edge weights are small non-negative integers.
//
// Graph (directed), weights in parentheses:
//   0 -> 1 (2), 0 -> 2 (5), 0 -> 5 (12)
//   1 -> 2 (1), 1 -> 3 (4)
//   2 -> 3 (1), 2 -> 4 (6)
//   3 -> 4 (2), 3 -> 5 (7)
//   4 -> 5 (1)
//
// Hand-verified shortest distances from 0:
//   0:0, 1:2 (0->1), 2:3 (0->1->2), 3:4 (0->1->2->3),
//   4:6 (0->1->2->3->4), 5:7 (0->1->2->3->4->5)
//
// Expected output:
//   Distance to 0: 0
//   Distance to 1: 2
//   Distance to 2: 3
//   Distance to 3: 4
//   Distance to 4: 6
//   Distance to 5: 7
//   Path to 5: 0 -> 1 -> 2 -> 3 -> 4 -> 5

using System;
using System.Collections.Generic;

class DialAlgorithmExamples
{
    static void Main()
    {
        int n = 6;
        var graph = new List<(int To, int Weight)>[n];
        for (int i = 0; i < n; i++) graph[i] = new List<(int, int)>();

        void AddEdge(int from, int to, int weight) => graph[from].Add((to, weight));

        AddEdge(0, 1, 2);
        AddEdge(0, 2, 5);
        AddEdge(0, 5, 12);
        AddEdge(1, 2, 1);
        AddEdge(1, 3, 4);
        AddEdge(2, 3, 1);
        AddEdge(2, 4, 6);
        AddEdge(3, 4, 2);
        AddEdge(3, 5, 7);
        AddEdge(4, 5, 1);

        const int maxWeight = 12;
        int maxDistance = maxWeight * (n - 1); // upper bound on any shortest path
        var buckets = new List<int>[maxDistance + 1];
        for (int i = 0; i < buckets.Length; i++) buckets[i] = new List<int>();

        var dist = new int[n];
        var prev = new int[n];
        Array.Fill(dist, int.MaxValue);
        Array.Fill(prev, -1);

        dist[0] = 0;
        buckets[0].Add(0);
        int remaining = 1; // vertices currently sitting in buckets

        for (int d = 0; d <= maxDistance && remaining > 0; d++)
        {
            while (buckets[d].Count > 0)
            {
                int last = buckets[d].Count - 1;
                int u = buckets[d][last];
                buckets[d].RemoveAt(last);
                remaining--;

                if (dist[u] != d) continue; // stale entry, already improved

                foreach (var (to, weight) in graph[u])
                {
                    int candidate = d + weight;
                    if (candidate < dist[to])
                    {
                        dist[to] = candidate;
                        prev[to] = u;
                        buckets[candidate].Add(to);
                        remaining++;
                    }
                }
            }
        }

        for (int i = 0; i < n; i++)
            Console.WriteLine($"Distance to {i}: {dist[i]}");

        var path = new List<int>();
        for (int at = 5; at != -1; at = prev[at]) path.Add(at);
        path.Reverse();
        Console.WriteLine("Path to 5: " + string.Join(" -> ", path));
    }
}
