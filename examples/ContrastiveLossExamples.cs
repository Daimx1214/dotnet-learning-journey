// Contrastive learning (NT-Xent loss, as in SimCLR): an anchor embedding
// should be similar to its positive partner (another view of the same
// input) and dissimilar to negatives (other inputs in the batch).
// The loss is cross-entropy over temperature-scaled cosine similarities;
// a lower temperature sharpens the softmax and punishes hard negatives more.

using System;
using System.Linq;

class Program
{
    static double Cosine(double[] a, double[] b)
    {
        double dot = a.Zip(b, (x, y) => x * y).Sum();
        double na = Math.Sqrt(a.Sum(x => x * x));
        double nb = Math.Sqrt(b.Sum(x => x * x));
        return dot / (na * nb);
    }

    // NT-Xent for one anchor: similarities[0] is the positive pair,
    // the rest are negatives. Returns -log softmax(positive / tau).
    static double NtXent(double[] similarities, double temperature)
    {
        double[] scaled = similarities.Select(s => s / temperature).ToArray();
        double max = scaled.Max(); // subtract max for numerical stability
        double[] exp = scaled.Select(s => Math.Exp(s - max)).ToArray();
        double pPositive = exp[0] / exp.Sum();
        Console.WriteLine($"  tau = {temperature:F1}: P(positive) = {pPositive:F4}, " +
                          $"loss = {-Math.Log(pPositive):F4}");
        return -Math.Log(pPositive);
    }

    static void Main()
    {
        double[] anchor = { 1.0, 0.0 };
        double[] positive = { 0.8, 0.6 };   // unit vector, cos = 0.8
        double[] negative = { 0.0, 1.0 };   // orthogonal, cos = 0.0
        Console.WriteLine($"cos(anchor, positive) = {Cosine(anchor, positive):F4}");
        Console.WriteLine($"cos(anchor, negative) = {Cosine(anchor, negative):F4}");

        // One positive (sim 0.8) against three negatives (0.1, 0.2, -0.1).
        double[] sims = { 0.8, 0.1, 0.2, -0.1 };
        Console.WriteLine("Same similarities, different temperatures:");
        NtXent(sims, 0.1); // sharp: positive dominates, loss near zero
        NtXent(sims, 0.5);
        NtXent(sims, 1.0); // soft: negatives steal probability mass

        // A hard negative almost as similar as the positive hurts most
        // at low temperature -- that gradient is what teaches separation.
        Console.WriteLine("Hard negative (sim 0.75) at tau = 0.1:");
        NtXent(new[] { 0.8, 0.75, 0.1 }, 0.1);
    }
}
