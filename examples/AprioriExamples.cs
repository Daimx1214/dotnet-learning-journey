// Apriori association-rule mining: find itemsets that appear together
// often (support), then turn them into rules scored by confidence and lift.
// Key property: every subset of a frequent itemset is also frequent, so
// candidates whose subsets are infrequent can be pruned without counting.
using System;
using System.Collections.Generic;
using System.Linq;

class AprioriExamples
{
    static int SupportCount(List<HashSet<string>> transactions, IEnumerable<string> itemset)
    {
        var set = itemset.ToList();
        return transactions.Count(t => set.All(t.Contains));
    }

    static void Main()
    {
        var transactions = new List<HashSet<string>>
        {
            new() { "bread", "milk" },
            new() { "bread", "diaper", "beer", "eggs" },
            new() { "milk", "diaper", "beer", "cola" },
            new() { "bread", "milk", "diaper", "beer" },
            new() { "bread", "milk", "diaper", "cola" },
        };
        int n = transactions.Count;
        int minSupport = 3; // itemset must appear in at least 3 of 5 baskets

        var items = transactions.SelectMany(t => t).Distinct().OrderBy(x => x).ToList();
        var frequent1 = items
            .Where(i => SupportCount(transactions, new[] { i }) >= minSupport)
            .ToList();
        Console.WriteLine("Frequent items: " + string.Join(", ",
            frequent1.Select(i => $"{i} ({SupportCount(transactions, new[] { i })})")));

        var frequent2 = new List<(string A, string B, int Count)>();
        for (int i = 0; i < frequent1.Count; i++)
            for (int j = i + 1; j < frequent1.Count; j++)
            {
                int c = SupportCount(transactions, new[] { frequent1[i], frequent1[j] });
                if (c >= minSupport) frequent2.Add((frequent1[i], frequent1[j], c));
            }
        Console.WriteLine("Frequent pairs: " + string.Join(", ",
            frequent2.Select(p => $"{{{p.A}, {p.B}}} ({p.Count})")));

        // Rule diaper -> beer: confidence and lift.
        double supDiaper = SupportCount(transactions, new[] { "diaper" }) / (double)n;
        double supBeer = SupportCount(transactions, new[] { "beer" }) / (double)n;
        double supBoth = SupportCount(transactions, new[] { "diaper", "beer" }) / (double)n;
        double confidence = supBoth / supDiaper;
        double lift = confidence / supBeer;
        Console.WriteLine($"diaper -> beer: support {supBoth:F2}, " +
                          $"confidence {confidence:F2}, lift {lift:F2}");
        // support 3/5 = 0.60, confidence 0.60/0.80 = 0.75, lift 0.75/0.60 = 1.25
    }
}
