// PassAtKExamples.cs
// The pass@k metric used to evaluate code-generation models: given n sampled
// solutions of which c pass the tests, what is the probability that at least
// one of k randomly chosen samples passes? The unbiased estimator is
//   pass@k = 1 - C(n - c, k) / C(n, k)
// computed here in the numerically stable product form.

using System;

public static class PassAtKExamples
{
    // Unbiased pass@k estimator. Requires n >= k.
    // Product form: 1 - prod_{i=n-c+1..n} (1 - k / i)
    // avoids huge binomial coefficients.
    public static double PassAtK(int n, int c, int k)
    {
        if (k > n) throw new ArgumentException("k must be <= n");
        if (c == 0) return 0.0;
        if (n - c < k) return 1.0; // every k-subset contains a correct sample

        double allWrong = 1.0;
        for (int i = n - c + 1; i <= n; i++)
            allWrong *= 1.0 - (double)k / i;
        return 1.0 - allWrong;
    }

    public static void Main()
    {
        // 20 samples, 5 correct: a single try succeeds 25% of the time,
        // but allowing 5 or 10 tries pushes success above 80% / 98%.
        Console.WriteLine($"n=20, c=5, pass@1  = {PassAtK(20, 5, 1):F4}");   // 0.2500
        Console.WriteLine($"n=20, c=5, pass@5  = {PassAtK(20, 5, 5):F4}");   // 0.8063
        Console.WriteLine($"n=20, c=5, pass@10 = {PassAtK(20, 5, 10):F4}");  // 0.9837

        // 10 samples, 3 correct.
        Console.WriteLine($"n=10, c=3, pass@1  = {PassAtK(10, 3, 1):F4}");   // 0.3000
        Console.WriteLine($"n=10, c=3, pass@5  = {PassAtK(10, 3, 5):F4}");   // 0.9167
        Console.WriteLine($"n=10, c=3, pass@10 = {PassAtK(10, 3, 10):F4}");  // 1.0000

        // Edge cases: no correct sample, and every sample correct.
        Console.WriteLine($"n=20, c=0,  pass@5 = {PassAtK(20, 0, 5):F4}");   // 0.0000
        Console.WriteLine($"n=20, c=20, pass@5 = {PassAtK(20, 20, 5):F4}");  // 1.0000
    }
}
