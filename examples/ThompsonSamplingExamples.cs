// Thompson sampling for a Bernoulli bandit: each arm keeps a Beta(alpha,
// beta) posterior over its success rate, starting from the uniform
// Beta(1, 1) prior. Each round samples one rate per arm from its posterior
// and pulls the arm with the largest sample, which automatically balances
// exploration and exploitation.
using System;

class ThompsonSamplingExamples
{
    // Marsaglia-Tsang gamma sampler, used to draw Beta(alpha, beta) as
    // X / (X + Y) with X ~ Gamma(alpha), Y ~ Gamma(beta).
    static double GammaSample(Random rng, double shape)
    {
        if (shape < 1.0)
        {
            double u = rng.NextDouble();
            return GammaSample(rng, shape + 1.0) * Math.Pow(u, 1.0 / shape);
        }
        double d = shape - 1.0 / 3.0;
        double c = 1.0 / Math.Sqrt(9.0 * d);
        while (true)
        {
            double x, v;
            do
            {
                // Box-Muller normal draw.
                double u1 = 1.0 - rng.NextDouble();
                double u2 = rng.NextDouble();
                x = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
                v = 1.0 + c * x;
            } while (v <= 0);
            v = v * v * v;
            double u = rng.NextDouble();
            if (u < 1.0 - 0.0331 * x * x * x * x) return d * v;
            if (Math.Log(u) < 0.5 * x * x + d * (1.0 - v + Math.Log(v))) return d * v;
        }
    }

    static double BetaSample(Random rng, double a, double b)
    {
        double x = GammaSample(rng, a);
        double y = GammaSample(rng, b);
        return x / (x + y);
    }

    static void Main()
    {
        // Posterior after observed pulls: arm A 8 successes / 2 failures,
        // arm B 3 successes / 7 failures, arm C untouched.
        var arms = new (string Name, double Alpha, double Beta)[]
        {
            ("A", 1 + 8, 1 + 2),
            ("B", 1 + 3, 1 + 7),
            ("C", 1, 1),
        };
        foreach (var arm in arms)
        {
            double mean = arm.Alpha / (arm.Alpha + arm.Beta);
            Console.WriteLine($"arm {arm.Name}: Beta({arm.Alpha}, {arm.Beta}) posterior mean = {mean:F4}");
        }

        // How often would Thompson sampling pick each arm next round?
        var rng = new Random(7);
        var picks = new int[arms.Length];
        const int rounds = 100_000;
        for (int r = 0; r < rounds; r++)
        {
            int best = 0;
            double bestSample = -1;
            for (int i = 0; i < arms.Length; i++)
            {
                double s = BetaSample(rng, arms[i].Alpha, arms[i].Beta);
                if (s > bestSample) { bestSample = s; best = i; }
            }
            picks[best]++;
        }
        for (int i = 0; i < arms.Length; i++)
            Console.WriteLine($"arm {arms[i].Name} picked in {(double)picks[i] / rounds:F4} of rounds");
    }
}
