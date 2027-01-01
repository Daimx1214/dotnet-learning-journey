# Matrix Factorization for Recommenders

Matrix factorization is the classic model behind collaborative filtering: it learns a short vector of latent factors for every user and every item from observed ratings or interactions. A user who likes action films and an item that is mostly action end up with aligned vectors, so their dot product predicts a high rating even if that user never rated that item. It powered many Netflix Prize solutions and remains a strong, fast baseline before reaching for deep learning.

## How It Works

- Arrange interactions as a sparse user-item matrix R, where R[u,i] is known only for a tiny fraction of pairs.
- Give each user a factor vector p_u and each item a factor vector q_i, both of length k (often 20-200).
- Predict with r_hat(u,i) = mu + b_u + b_i + dot(p_u, q_i), where mu is the global mean and b_u, b_i are user and item bias terms.
- Train by minimizing squared error on observed entries plus L2 regularization lambda * (||p_u||^2 + ||q_i||^2) to stop overfitting.
- Optimize with stochastic gradient descent (SGD) over observed ratings, or alternating least squares (ALS), which fixes one side and solves the other exactly.
- For implicit feedback (clicks, purchases), use confidence-weighted variants such as weighted ALS instead of plain ratings.
- Serve recommendations by scoring candidate items with the dot product and taking the top N, usually after filtering already-seen items.

## Worked Example

Take mu = 3.5, user bias b_u = 0.2, item bias b_i = -0.1, p_u = [0.8, 0.3], and q_i = [1.2, 0.5]. The dot product is 0.8*1.2 + 0.3*0.5 = 0.96 + 0.15 = 1.11, so the prediction is 3.5 + 0.2 - 0.1 + 1.11 = 4.71. If the true rating is 5, the error is e = 0.29. One SGD step with learning rate 0.05 and lambda = 0.02 updates p_u to [0.8166, 0.30695] and q_i to [1.2104, 0.50385], moving the prediction to about 4.743, closer to 5. Across three held-out ratings with errors 0.29, -0.40, and 0.10, RMSE = sqrt((0.0841 + 0.16 + 0.01) / 3) = about 0.291.

## Code Sketch

```csharp
double Predict(double mu, double bu, double bi, double[] p, double[] q)
{
    double dot = 0;
    for (int f = 0; f < p.Length; f++) dot += p[f] * q[f];
    return mu + bu + bi + dot;
}
// Predict(3.5, 0.2, -0.1, new[]{0.8,0.3}, new[]{1.2,0.5}) == 4.71

void SgdStep(double[] p, double[] q, double error, double lr, double lambda)
{
    for (int f = 0; f < p.Length; f++)
    {
        double pf = p[f], qf = q[f];
        p[f] += lr * (error * qf - lambda * pf);
        q[f] += lr * (error * pf - lambda * qf);
    }
}
```

- Cold start is the main weakness: a brand-new user or item has no learned factors, so fall back to popularity, content features, or bias-only predictions.
- More factors k fit training data better but can memorize noise; tune k and lambda on a validation split, and consider time-aware splits because random splits leak future behavior.

## Key Takeaways

- A rating is modeled as global mean + biases + dot product of learned user and item factor vectors.
- SGD and ALS both minimize regularized squared error over observed entries only.
- Regularization and factor count control the bias-variance tradeoff; validate, do not guess.
- Matrix factorization is fast and interpretable enough to beat, and any fancier model should be compared against it.
