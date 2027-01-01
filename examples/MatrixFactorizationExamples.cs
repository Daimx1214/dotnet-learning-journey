// Matrix factorization for recommender systems: learn a latent factor
// vector per user and per item so that dot(user, item) + biases predicts
// the observed rating. Trained with stochastic gradient descent on the
// squared error plus L2 regularization.
using System;
using System.Collections.Generic;

class MatrixFactorizationExamples
{
    static void Main()
    {
        // (user, item, rating) on a 1-5 scale; 4 users, 5 items.
        var ratings = new List<(int U, int I, double R)>
        {
            (0, 0, 5), (0, 1, 4), (0, 2, 1), (0, 3, 2),
            (1, 0, 4), (1, 1, 5), (1, 2, 2), (1, 4, 1),
            (2, 0, 1), (2, 2, 5), (2, 3, 4), (2, 4, 5),
            (3, 1, 2), (3, 2, 4), (3, 3, 5), (3, 4, 4),
        };
        const int users = 4, items = 5, k = 2;
        double mu = 0;
        foreach (var r in ratings) mu += r.R;
        mu /= ratings.Count;
        Console.WriteLine($"global mean mu = {mu:F4}");

        // Deterministic small init so the run is reproducible.
        var rng = new Random(42);
        var p = new double[users, k];
        var q = new double[items, k];
        for (int u = 0; u < users; u++)
            for (int f = 0; f < k; f++) p[u, f] = rng.NextDouble() * 0.2 - 0.1;
        for (int i = 0; i < items; i++)
            for (int f = 0; f < k; f++) q[i, f] = rng.NextDouble() * 0.2 - 0.1;
        var bu = new double[users];
        var bi = new double[items];

        double Predict(int u, int i)
        {
            double s = mu + bu[u] + bi[i];
            for (int f = 0; f < k; f++) s += p[u, f] * q[i, f];
            return s;
        }
        double Rmse()
        {
            double se = 0;
            foreach (var r in ratings) { double e = r.R - Predict(r.U, r.I); se += e * e; }
            return Math.Sqrt(se / ratings.Count);
        }

        Console.WriteLine($"train RMSE before training = {Rmse():F4}");
        const double lr = 0.03, reg = 0.05;
        for (int epoch = 0; epoch < 100; epoch++)
        {
            foreach (var (u, i, r) in ratings)
            {
                double err = r - Predict(u, i);
                bu[u] += lr * (err - reg * bu[u]);
                bi[i] += lr * (err - reg * bi[i]);
                for (int f = 0; f < k; f++)
                {
                    double puf = p[u, f], qif = q[i, f];
                    p[u, f] += lr * (err * qif - reg * puf);
                    q[i, f] += lr * (err * puf - reg * qif);
                }
            }
        }
        Console.WriteLine($"train RMSE after 100 epochs = {Rmse():F4}");
        // Held-out style checks: user 0 liked items 0/1, user 2 liked 2/3/4.
        Console.WriteLine($"predict user0,item4 (unseen) = {Predict(0, 4):F4}");
        Console.WriteLine($"predict user2,item1 (unseen) = {Predict(2, 1):F4}");
        Console.WriteLine($"predict user3,item0 (unseen) = {Predict(3, 0):F4}");
    }
}
