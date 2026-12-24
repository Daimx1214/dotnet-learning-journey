// A small decision tree classifier: greedy split search minimizing the
// weighted Gini impurity, built recursively to a maximum depth.
// Data: (temperature C, humidity %) -> play outside (1) or not (0).
// Drop into a console project and run; no external packages needed.
using System;
using System.Collections.Generic;
using System.Linq;

class DecisionTreeExamples
{
    class Node
    {
        public int Feature = -1;      // -1 means leaf
        public double Threshold;
        public Node? Left, Right;
        public int Prediction;
        public int Count;
    }

    static double Gini(List<int> labels)
    {
        if (labels.Count == 0) return 0;
        double p1 = labels.Count(v => v == 1) / (double)labels.Count;
        double p0 = 1 - p1;
        return 1 - p0 * p0 - p1 * p1;
    }

    static Node Build(double[][] x, int[] y, List<int> idx, int depth, int maxDepth)
    {
        var labels = idx.Select(i => y[i]).ToList();
        var node = new Node
        {
            Prediction = labels.Count(v => v == 1) * 2 >= labels.Count ? 1 : 0,
            Count = idx.Count,
        };
        if (depth == maxDepth || Gini(labels) == 0 || idx.Count < 2)
            return node;

        double bestScore = double.MaxValue;
        int bestFeature = -1;
        double bestThreshold = 0;

        for (int f = 0; f < x[0].Length; f++)
        {
            var values = idx.Select(i => x[i][f]).Distinct().OrderBy(v => v).ToList();
            for (int t = 0; t + 1 < values.Count; t++)
            {
                double threshold = (values[t] + values[t + 1]) / 2;
                var left = idx.Where(i => x[i][f] <= threshold).Select(i => y[i]).ToList();
                var right = idx.Where(i => x[i][f] > threshold).Select(i => y[i]).ToList();
                double score = (left.Count * Gini(left) + right.Count * Gini(right)) / idx.Count;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestFeature = f;
                    bestThreshold = threshold;
                }
            }
        }

        if (bestFeature < 0 || bestScore >= Gini(labels))
            return node; // no split improves purity

        node.Feature = bestFeature;
        node.Threshold = bestThreshold;
        node.Left = Build(x, y, idx.Where(i => x[i][bestFeature] <= bestThreshold).ToList(), depth + 1, maxDepth);
        node.Right = Build(x, y, idx.Where(i => x[i][bestFeature] > bestThreshold).ToList(), depth + 1, maxDepth);
        return node;
    }

    static int Predict(Node node, double[] row)
    {
        while (node.Feature >= 0)
            node = (row[node.Feature] <= node.Threshold ? node.Left : node.Right)!;
        return node.Prediction;
    }

    static void Print(Node node, string[] names, string indent)
    {
        if (node.Feature < 0)
        {
            Console.WriteLine($"{indent}predict {node.Prediction}  ({node.Count} samples)");
            return;
        }
        Console.WriteLine($"{indent}if {names[node.Feature]} <= {node.Threshold:F1}:");
        Print(node.Left!, names, indent + "  ");
        Console.WriteLine($"{indent}else:");
        Print(node.Right!, names, indent + "  ");
    }

    static void Main()
    {
        double[][] x =
        {
            new[] { 22.0, 40.0 }, new[] { 24.0, 45.0 }, new[] { 26.0, 50.0 },
            new[] { 28.0, 55.0 }, new[] { 30.0, 60.0 }, new[] { 21.0, 85.0 },
            new[] { 23.0, 90.0 }, new[] { 25.0, 80.0 }, new[] { 35.0, 40.0 },
            new[] { 37.0, 45.0 }, new[] { 33.0, 85.0 }, new[] { 20.0, 50.0 },
        };
        int[] y = { 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 1 };
        string[] names = { "temperature", "humidity" };

        Console.WriteLine($"Root Gini impurity: {Gini(y.ToList()):F4} " +
                          $"({y.Count(v => v == 1)} play / {y.Count(v => v == 0)} skip)");

        var tree = Build(x, y, Enumerable.Range(0, x.Length).ToList(), 0, maxDepth: 3);
        Print(tree, names, "");

        int correct = 0;
        for (int i = 0; i < x.Length; i++)
            if (Predict(tree, x[i]) == y[i]) correct++;
        Console.WriteLine($"Training accuracy: {correct}/{x.Length}");

        double[] today = { 27.0, 48.0 };
        Console.WriteLine($"Today (27C, 48% humidity): predict {Predict(tree, today)}");
        double[] muggy = { 27.0, 88.0 };
        Console.WriteLine($"Muggy day (27C, 88% humidity): predict {Predict(tree, muggy)}");
    }
}
