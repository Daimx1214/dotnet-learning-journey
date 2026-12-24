// Logistic regression trained with batch gradient descent on the log loss.
// Data: (hours studied, practice problems solved) -> passed (1) or not (0).
// Drop into a console project and run; no external packages needed.
using System;

class LogisticRegressionExamples
{
    static double Sigmoid(double z) => 1.0 / (1.0 + Math.Exp(-z));

    static void Main()
    {
        // Features are roughly on a 0-10 scale, so plain gradient descent
        // with a modest learning rate converges without standardization.
        double[][] x =
        {
            new[] { 1.0, 2.0 }, new[] { 2.0, 1.0 }, new[] { 2.0, 3.0 },
            new[] { 3.0, 2.0 }, new[] { 3.0, 4.0 }, new[] { 4.0, 3.0 },
            new[] { 6.0, 7.0 }, new[] { 7.0, 6.0 }, new[] { 7.0, 8.0 },
            new[] { 8.0, 7.0 }, new[] { 9.0, 8.0 }, new[] { 8.0, 9.0 },
        };
        int[] y = { 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1 };

        double w1 = 0, w2 = 0, b = 0;
        const double lr = 0.1;
        const int epochs = 2000;
        int n = x.Length;

        double LogLoss()
        {
            double total = 0;
            for (int i = 0; i < n; i++)
            {
                double p = Sigmoid(w1 * x[i][0] + w2 * x[i][1] + b);
                p = Math.Clamp(p, 1e-12, 1 - 1e-12);
                total += -(y[i] * Math.Log(p) + (1 - y[i]) * Math.Log(1 - p));
            }
            return total / n;
        }

        Console.WriteLine($"Initial log loss: {LogLoss():F4} (ln 2 = {Math.Log(2):F4})");

        for (int epoch = 0; epoch < epochs; epoch++)
        {
            double g1 = 0, g2 = 0, gb = 0;
            for (int i = 0; i < n; i++)
            {
                double p = Sigmoid(w1 * x[i][0] + w2 * x[i][1] + b);
                double err = p - y[i]; // d(log loss)/d(z) for one sample
                g1 += err * x[i][0];
                g2 += err * x[i][1];
                gb += err;
            }
            w1 -= lr * g1 / n;
            w2 -= lr * g2 / n;
            b -= lr * gb / n;
        }

        Console.WriteLine($"Final log loss:   {LogLoss():F4}");
        Console.WriteLine($"Weights: w1 = {w1:F4}, w2 = {w2:F4}, b = {b:F4}");

        int correct = 0;
        for (int i = 0; i < n; i++)
        {
            double p = Sigmoid(w1 * x[i][0] + w2 * x[i][1] + b);
            int predicted = p >= 0.5 ? 1 : 0;
            if (predicted == y[i]) correct++;
            Console.WriteLine(
                $"hours={x[i][0]:0} problems={x[i][1]:0}  p(pass)={p:F4}  " +
                $"predicted={predicted} actual={y[i]}");
        }
        Console.WriteLine($"Training accuracy: {correct}/{n}");

        // A borderline new student: 5 hours, 5 problems.
        double pNew = Sigmoid(w1 * 5 + w2 * 5 + b);
        Console.WriteLine($"New student (5, 5): p(pass) = {pNew:F4}");
    }
}
