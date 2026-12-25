// TF-IDF document vectors with cosine-similarity ranking for a query.
// idf(term) = ln(N / df), tf = raw count in the document.
// Drop into a console project and run; no external packages needed.
using System;
using System.Collections.Generic;
using System.Linq;

class TfIdfExamples
{
    static Dictionary<string, double> Vector(
        string text, Dictionary<string, double> idf)
    {
        var vec = new Dictionary<string, double>();
        foreach (string word in text.Split(' '))
            vec[word] = vec.GetValueOrDefault(word) + 1.0;   // term frequency
        foreach (string word in vec.Keys.ToList())
            vec[word] *= idf.GetValueOrDefault(word);
        return vec;
    }

    static double Cosine(Dictionary<string, double> a,
                         Dictionary<string, double> b)
    {
        double dot = 0, normA = 0, normB = 0;
        foreach (var (word, weight) in a)
        {
            dot += weight * b.GetValueOrDefault(word);
            normA += weight * weight;
        }
        foreach (double weight in b.Values) normB += weight * weight;
        return dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }

    static void Main()
    {
        string[] docs =
        {
            "the cat sat on the mat",
            "the dog sat on the log",
            "cat and dog are friends",
        };
        int n = docs.Length;

        var df = new Dictionary<string, int>();
        foreach (string doc in docs)
            foreach (string word in doc.Split(' ').Distinct())
                df[word] = df.GetValueOrDefault(word) + 1;

        var idf = new Dictionary<string, double>();
        foreach (var (word, count) in df)
            idf[word] = Math.Log((double)n / count);

        Console.WriteLine($"idf(cat) = ln(3/2) = {idf["cat"]:F4}");
        Console.WriteLine($"idf(the) = ln(3/2) = {idf["the"]:F4}");
        Console.WriteLine($"idf(mat) = ln(3/1) = {idf["mat"]:F4}");

        var query = Vector("cat mat", idf);
        for (int i = 0; i < n; i++)
        {
            double score = Cosine(query, Vector(docs[i], idf));
            Console.WriteLine($"doc {i} \"{docs[i]}\"  cosine = {score:F4}");
        }
        // Doc 0 contains both query terms, so it must rank first;
        // doc 1 shares neither "cat" nor "mat", so its score is 0.
    }
}
