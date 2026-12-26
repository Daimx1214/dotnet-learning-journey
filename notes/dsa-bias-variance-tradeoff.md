# Bias-Variance Tradeoff

Every supervised model makes errors for three different reasons, and the bias-variance decomposition separates them. Understanding which one dominates tells you whether to make the model more complex, collect more data, or accept that the remaining error is just noise.

## How It Works

For squared error at a fixed input `x`, with true function `f(x)`, noisy target `y = f(x) + noise`, and predictions `f-hat(x)` that vary depending on which training set we happened to draw:

```text
E[(y - f-hat(x))^2] = Bias^2 + Variance + Irreducible noise
Bias     = E[f-hat(x)] - f(x)          (systematic error)
Variance = E[(f-hat(x) - E[f-hat(x)])^2]  (sensitivity to the training set)
Noise    = Var(noise)                  (cannot be reduced by any model)
```

- **High bias (underfitting):** the model is too simple to capture the pattern, so it is wrong in the same way on every training set. A straight line fitted to curved data is the classic case.
- **High variance (overfitting):** the model is so flexible that it memorizes quirks of its particular training set, so predictions swing wildly from one training set to the next.
- **Irreducible noise:** randomness in the target itself. No model can predict it, so it sets a floor under the achievable error.

Increasing model complexity usually lowers bias but raises variance, so total error is U-shaped in complexity. The sweet spot is where the sum, not either term alone, is smallest.

## Worked Example

Suppose the true value is `f(x) = 10` and the noise variance is `4`. We train three models on four different training sets each and record their predictions at `x`:

| Model | Predictions | Mean | Bias^2 | Variance | Noise | Total expected MSE |
|-------|-------------|------|--------|----------|-------|--------------------|
| A (underfit) | 7, 9, 7, 9 | 8.0 | (8-10)^2 = 4.00 | 1.00 | 4 | 9.00 |
| B (overfit) | 7, 13, 7, 13 | 10.0 | (10-10)^2 = 0.00 | 9.00 | 4 | 13.00 |
| C (balanced) | 8, 11, 8, 11 | 9.5 | (9.5-10)^2 = 0.25 | 2.25 | 4 | 6.50 |

Check model C by hand: predictions average to `(8+11+8+11)/4 = 9.5`, so bias is `-0.5` and bias squared is `0.25`. Deviations from the mean are `-1.5, +1.5, -1.5, +1.5`, each squaring to `2.25`, so variance is `2.25`. The MSE against the true value (ignoring noise) is `((8-10)^2 + (11-10)^2 + (8-10)^2 + (11-10)^2)/4 = (4+1+4+1)/4 = 2.5`, which equals `0.25 + 2.25` exactly, as the decomposition promises. Adding the noise floor of `4` gives `6.5`.

Model B is unbiased on average yet has the worst total error, because its variance swamps everything. Model A is stable but systematically low. Model C accepts a small bias in exchange for much lower variance and wins overall.

```csharp
double ExpectedMse(double[] predictions, double trueValue, double noiseVariance)
{
    double mean = predictions.Average();
    double biasSquared = (mean - trueValue) * (mean - trueValue);
    double variance = predictions.Average(p => (p - mean) * (p - mean));
    return biasSquared + variance + noiseVariance;
}

// ExpectedMse(new[] { 8.0, 11.0, 8.0, 11.0 }, 10.0, 4.0) == 6.5
```

## When to Use

- Training error and validation error both high: high bias. Use a more complex model, add features, or reduce regularization.
- Training error low but validation error high: high variance. Add training data, regularize, prune, or ensemble (bagging averages away variance; boosting mainly attacks bias).
- Both errors close and plateaued: you may be near the noise floor, and more complexity will only add variance.

A common pitfall is judging by bias alone: an unbiased but unstable model, like B above, can be worse than a slightly biased stable one.

## Key Takeaways

- Expected squared error splits into bias squared plus variance plus irreducible noise.
- Underfitting means high bias; overfitting means high variance; complexity trades one for the other.
- In the worked example the balanced model (total 6.5) beats both the underfit model (9.0) and the unbiased overfit model (13.0).
- Diagnose with the train/validation gap before changing the model, and remember the noise floor cannot be modeled away.
