// BM25 ranking for keyword search: term frequency saturation plus
// document-length normalization, weighted by inverse document frequency.
using System;
using System.Collections.Generic;
using System.Linq;

class Bm25Examples
{
    const double K1 = 1.2;   // term-frequency saturation
    const double B = 0.75;   // length-normalization strength

    static double Idf(int docCount, int docFreq)
        => Math.Log(1.0 + (docCount - docFreq + 0.5) / (docFreq + 0.5));

    static double Score(string[] doc, string[] query, string[][] corpus)
    {
        double avgLen = corpus.Average(d => d.Length);
        double score = 0.0;
        foreach (string term in query.Distinct())
        {
            int tf = doc.Count(t => t == term);
            if (tf == 0) continue;
            int df = corpus.Count(d => d.Contains(term));
            double idf = Idf(corpus.Length, df);
            double norm = tf * (K1 + 1.0)
                        / (tf + K1 * (1.0 - B + B * doc.Length / avgLen));
            score += idf * norm;
        }
        return score;
    }

    static void Main()
    {
        string[][] corpus =
        {
            "the cat sat on the mat".Split(' '),
            "the dog barked at the cat".Split(' '),
            "birds fly over green hills and quiet lakes".Split(' '),
        };
        string[] query = { "cat", "mat" };

        Console.WriteLine($"idf(cat) = {Idf(3, 2):F4}");  // in 2 of 3 docs
        Console.WriteLine($"idf(mat) = {Idf(3, 1):F4}");  // in 1 of 3 docs
        for (int i = 0; i < corpus.Length; i++)
            Console.WriteLine($"doc {i} score = {Score(corpus[i], query, corpus):F4}");

        // Saturation: repeating a term helps less and less.
        string[] once = { "cat", "a", "b", "c", "d", "e" };
        string[] thrice = { "cat", "cat", "cat", "a", "b", "c" };
        string[][] toy = { once, thrice, corpus[2] };
        Console.WriteLine($"tf=1 score = {Score(once, new[] { "cat" }, toy):F4}");
        Console.WriteLine($"tf=3 score = {Score(thrice, new[] { "cat" }, toy):F4}");
    }
}
