// BLEU score for machine translation / text generation evaluation.
// BLEU combines clipped n-gram precisions (geometric mean) with a
// brevity penalty that punishes candidates shorter than the reference.
using System;
using System.Collections.Generic;

class BleuScoreExamples
{
    static Dictionary<string, int> NGramCounts(string[] tokens, int n)
    {
        var counts = new Dictionary<string, int>();
        for (int i = 0; i + n <= tokens.Length; i++)
        {
            string gram = string.Join(" ", tokens, i, n);
            counts[gram] = counts.GetValueOrDefault(gram) + 1;
        }
        return counts;
    }

    // Clipped precision: a candidate n-gram can match at most as many
    // times as it appears in the reference (stops "the the the" gaming).
    static double ClippedPrecision(string[] candidate, string[] reference, int n)
    {
        var candidateCounts = NGramCounts(candidate, n);
        var referenceCounts = NGramCounts(reference, n);
        int clippedMatches = 0, total = 0;
        foreach (var pair in candidateCounts)
        {
            total += pair.Value;
            clippedMatches += Math.Min(pair.Value, referenceCounts.GetValueOrDefault(pair.Key));
        }
        return total == 0 ? 0 : (double)clippedMatches / total;
    }

    static double Bleu(string[] candidate, string[] reference, int maxN)
    {
        double logSum = 0;
        for (int n = 1; n <= maxN; n++)
        {
            double precision = ClippedPrecision(candidate, reference, n);
            if (precision == 0) return 0; // no smoothing: one zero kills BLEU
            logSum += Math.Log(precision);
        }
        double brevityPenalty = candidate.Length >= reference.Length
            ? 1.0
            : Math.Exp(1.0 - (double)reference.Length / candidate.Length);
        return brevityPenalty * Math.Exp(logSum / maxN);
    }

    static void Main()
    {
        string[] candidate = "the cat sat on the mat".Split(' ');
        string[] reference = "the cat is on the mat".Split(' ');

        for (int n = 1; n <= 4; n++)
            Console.WriteLine($"{n}-gram precision: {ClippedPrecision(candidate, reference, n):F4}");

        // p1 = 5/6, p2 = 3/5, equal lengths so brevity penalty = 1:
        // BLEU-2 = sqrt(5/6 * 3/5) = sqrt(0.5) ~ 0.7071.
        Console.WriteLine($"BLEU-2: {Bleu(candidate, reference, 2):F4}");

        // p4 = 0 (no matching 4-gram), so unsmoothed BLEU-4 collapses to 0
        // even though the sentence is mostly right — BLEU's known harshness
        // on short sentences.
        Console.WriteLine($"BLEU-4: {Bleu(candidate, reference, 4):F4}");

        // Identical candidate and reference score a perfect 1.
        Console.WriteLine($"BLEU-4 identical: {Bleu(reference, reference, 4):F4}");

        // A too-short candidate is punished by the brevity penalty:
        // "the cat" has perfect precision but BP = exp(1 - 6/2) = e^-2 ~ 0.1353.
        string[] shortCandidate = "the cat".Split(' ');
        Console.WriteLine($"BLEU-2 short: {Bleu(shortCandidate, reference, 2):F4}");
    }
}
