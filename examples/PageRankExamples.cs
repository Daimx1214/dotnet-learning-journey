// PageRank by power iteration with damping factor 0.85.
// Graph: A -> B, C ; B -> C ; C -> A ; D -> C.
// Drop into a console project and run; no external packages needed.
using System;
using System.Collections.Generic;

class PageRankExamples
{
    static void Main()
    {
        string[] nodes = { "A", "B", "C", "D" };
        var outLinks = new Dictionary<string, string[]>
        {
            ["A"] = new[] { "B", "C" },
            ["B"] = new[] { "C" },
            ["C"] = new[] { "A" },
            ["D"] = new[] { "C" },
        };
        int n = nodes.Length;
        const double damping = 0.85;

        var rank = new Dictionary<string, double>();
        foreach (string node in nodes) rank[node] = 1.0 / n;

        for (int iter = 0; iter < 100; iter++)
        {
            var next = new Dictionary<string, double>();
            foreach (string node in nodes)
                next[node] = (1.0 - damping) / n;   // random teleport term

            foreach (string node in nodes)
            {
                string[] outs = outLinks[node];
                if (outs.Length == 0)
                {
                    // Dangling node: spread its rank evenly over everyone.
                    foreach (string target in nodes)
                        next[target] += damping * rank[node] / n;
                }
                else
                {
                    foreach (string target in outs)
                        next[target] += damping * rank[node] / outs.Length;
                }
            }

            double delta = 0;
            foreach (string node in nodes)
                delta = Math.Max(delta, Math.Abs(next[node] - rank[node]));
            rank = next;
            if (delta < 1e-10)
            {
                Console.WriteLine($"Converged after {iter + 1} iterations");
                break;
            }
        }

        double total = 0;
        foreach (string node in nodes)
        {
            Console.WriteLine($"{node}: {rank[node]:F4}");
            total += rank[node];
        }
        Console.WriteLine($"Total rank: {total:F4} (must be 1)");
        // C collects links from A, B and D, so it should rank first;
        // D has no incoming links, so it keeps only the teleport share.
    }
}
