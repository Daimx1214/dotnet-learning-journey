# Bayesian Optimization

Bayesian optimization tunes expensive black-box functions, such as hyperparameter searches where each evaluation trains a full model. Instead of grid or random search, it builds a probabilistic surrogate of the objective and uses it to pick the next point to evaluate, balancing exploration of uncertain regions against exploitation of promising ones. It typically finds good settings in far fewer evaluations than grid search, at the cost of more machinery per step.

## How It Works

- Define the search space (learning rate, depth, regularization) and evaluate the objective at a few initial points, often chosen by Latin hypercube sampling.
- Fit a surrogate model, classically a Gaussian process (GP), which predicts a mean mu(x) and uncertainty sigma(x) at every unevaluated point.
- Score candidate points with an acquisition function that rewards high predicted mean and high uncertainty.
- Expected Improvement (EI) measures the expected gain over the current best f_best; Upper Confidence Bound (UCB) scores mu(x) + beta * sigma(x).
- Evaluate the true objective at the acquisition winner, add the result to the data, and refit the surrogate.
- Repeat until the evaluation budget runs out, then return the best observed point.
- Tree-structured Parzen Estimators (TPE), used by Optuna and Hyperopt, are a popular alternative surrogate that handles categorical and conditional spaces better than a plain GP.

## Worked Example

Suppose the best observed validation score is f_best = 0.65. Candidate 1 has GP mean mu = 0.72 and sigma = 0.10, so z = (0.72 - 0.65) / 0.10 = 0.70. With Phi(0.70) = 0.758 and phi(0.70) = 0.312, EI = (mu - f_best) * Phi(z) + sigma * phi(z) = 0.07*0.758 + 0.10*0.312 = about 0.0843. Candidate 2 looks safer: mu = 0.66, sigma = 0.02, giving z = 0.50 and EI = about 0.0140. EI therefore picks candidate 1, the uncertain but promising point. UCB with beta = 2 agrees: 0.72 + 2*0.10 = 0.92 versus 0.66 + 2*0.02 = 0.70.

## Code Sketch

```csharp
double ExpectedImprovement(double mu, double sigma, double fBest)
{
    if (sigma <= 0) return Math.Max(0, mu - fBest);
    double z = (mu - fBest) / sigma;
    double phi = Math.Exp(-z * z / 2) / Math.Sqrt(2 * Math.PI);
    double Phi = 0.5 * (1 + Erf(z / Math.Sqrt(2))); // implement Erf or use a library
    return (mu - fBest) * Phi + sigma * phi;
}
// ExpectedImprovement(0.72, 0.10, 0.65) approx 0.0843
// ExpectedImprovement(0.66, 0.02, 0.65) approx 0.0140
```

- GP surrogates scale as O(n^3) in the number of evaluations, which is fine for hundreds of trials but not for cheap functions evaluated millions of times.
- Noisy objectives need care: a lucky evaluation can become f_best and mislead EI, so use noise-aware acquisition or replicate evaluations near the optimum.

## Key Takeaways

- A surrogate model plus an acquisition function turns hyperparameter search into a sequential decision problem.
- EI and UCB both formalize the exploration-exploitation tradeoff; beta in UCB controls it directly.
- Bayesian optimization wins when evaluations are expensive and the dimension is modest (roughly under 20).
- Always report the best observed point, not the surrogate's predicted optimum, which may never have been evaluated.
