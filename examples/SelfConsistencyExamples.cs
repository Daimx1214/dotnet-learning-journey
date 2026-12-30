// SelfConsistencyExamples.cs
// Self-consistency decoding: sample several reasoning paths for the same
// question and take the majority-vote answer. If each path is independently
// correct with probability p > 0.5, the majority is correct more often
// than a single sample, and the gain grows with the number of samples.

using System;
using System.Collections.Generic;
using System.Linq;

public static class SelfConsistencyExamples
{
    // Most frequent answer among sampled paths (ties keep first seen).
    public static string MajorityVote(IEnumerable<string> answers)
    {
        var counts = new Dictionary<string, int>();
        string best = "";
        int bestCount = 0;
        foreach (string a in answers)
        {
            counts.TryGetValue(a, out int n);
            counts[a] = n + 1;
            if (counts[a] > bestCount)
            {
                bestCount = counts[a];
                best = a;
            }
        }
        return best;
    }

    // Probability that a majority of m independent paths is correct,
    // when each path is correct with probability p (m odd).
    public static double MajorityAccuracy(double p, int m)
    {
        double total = 0.0;
        for (int i = m / 2 + 1; i <= m; i++)
            total += Binomial(m, i) * Math.Pow(p, i) * Math.Pow(1 - p, m - i);
        return total;
    }

    private static double Binomial(int n, int k)
    {
        double result = 1.0;
        for (int i = 1; i <= k; i++)
            result = result * (n - k + i) / i;
        return result;
    }

    public static void Main()
    {
        // Nine sampled answers to one question: 42 wins the vote 5-2-1-1.
        string[] samples = { "42", "17", "42", "42", "9", "42", "17", "42", "3" };
        Console.WriteLine($"Vote winner: {MajorityVote(samples)}"); // 42
        Console.WriteLine("Counts: " + string.Join(", ",
            samples.GroupBy(s => s)
                   .OrderByDescending(g => g.Count())
                   .Select(g => $"{g.Key} x{g.Count()}")));

        // Expected accuracy when each path is right 60% of the time:
        // voting over more paths steadily beats a single sample.
        foreach (int m in new[] { 1, 3, 5, 9 })
            Console.WriteLine($"p=0.60, samples={m}: majority accuracy = {MajorityAccuracy(0.6, m):F4}");
        // 0.6000, 0.6480, 0.6826, 0.7334
    }
}
