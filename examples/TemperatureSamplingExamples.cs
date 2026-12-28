// Temperature sampling for language-model decoding.
// Dividing the logits by temperature T before softmax reshapes the
// distribution: T < 1 sharpens it toward the top token, T > 1 flattens
// it toward uniform, and T -> 0 approaches greedy decoding.
using System;

class TemperatureSamplingExamples
{
    static double[] SoftmaxWithTemperature(double[] logits, double temperature)
    {
        if (temperature <= 0) throw new ArgumentOutOfRangeException(nameof(temperature));
        double max = double.NegativeInfinity;
        foreach (double logit in logits)
            max = Math.Max(max, logit / temperature);

        var probabilities = new double[logits.Length];
        double sum = 0;
        for (int i = 0; i < logits.Length; i++)
        {
            probabilities[i] = Math.Exp(logits[i] / temperature - max);
            sum += probabilities[i];
        }
        for (int i = 0; i < probabilities.Length; i++)
            probabilities[i] /= sum;
        return probabilities;
    }

    static int Sample(double[] probabilities, Random random)
    {
        double roll = random.NextDouble();
        double cumulative = 0;
        for (int i = 0; i < probabilities.Length; i++)
        {
            cumulative += probabilities[i];
            if (roll < cumulative) return i;
        }
        return probabilities.Length - 1;
    }

    static void PrintDistribution(string label, double[] probabilities)
    {
        Console.Write(label + ": [");
        for (int i = 0; i < probabilities.Length; i++)
        {
            if (i > 0) Console.Write(", ");
            Console.Write(probabilities[i].ToString("F4"));
        }
        Console.WriteLine("]");
    }

    static void Main()
    {
        // Logits for three candidate next tokens, e.g. "cat", "dog", "fish".
        double[] logits = { 2.0, 1.0, 0.0 };

        PrintDistribution("T = 0.5 (sharper)", SoftmaxWithTemperature(logits, 0.5));
        PrintDistribution("T = 1.0 (plain)  ", SoftmaxWithTemperature(logits, 1.0));
        PrintDistribution("T = 2.0 (flatter)", SoftmaxWithTemperature(logits, 2.0));

        // Empirical check: sample 10,000 tokens at T = 1 with a fixed seed;
        // the observed frequencies should sit close to [0.6652, 0.2447, 0.0900].
        double[] probabilities = SoftmaxWithTemperature(logits, 1.0);
        var random = new Random(42);
        var counts = new int[logits.Length];
        for (int i = 0; i < 10_000; i++)
            counts[Sample(probabilities, random)]++;

        Console.WriteLine($"Sampled counts at T = 1: [{counts[0]}, {counts[1]}, {counts[2]}]");

        // Checks against the hand-computed distributions.
        double[] sharp = SoftmaxWithTemperature(logits, 0.5);
        double[] flat = SoftmaxWithTemperature(logits, 2.0);
        Console.WriteLine("T=0.5 top prob ~0.8668: " + (Math.Abs(sharp[0] - 0.8668) < 0.001));
        Console.WriteLine("T=2.0 top prob ~0.5065: " + (Math.Abs(flat[0] - 0.5065) < 0.001));
        Console.WriteLine("Sharper than plain:     " + (sharp[0] > probabilities[0]));
        Console.WriteLine("Flatter than plain:     " + (flat[0] < probabilities[0]));
    }
}
