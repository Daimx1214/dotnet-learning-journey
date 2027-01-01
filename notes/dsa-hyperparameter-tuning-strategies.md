# Hyperparameter Tuning: Grid, Random, and Bayesian Search

Hyperparameters such as learning rate, tree depth, and regularization strength control how a model learns, and they cannot be fitted by gradient descent on the training loss. Tuning searches this space by training the model under different settings and scoring each on validation data. The main strategies are grid search, random search, and Bayesian optimization, which differ in how cleverly they choose the next configuration to try.

## How It Works

- Define a search space: ranges for each hyperparameter, using log scale for quantities like learning rate that vary over orders of magnitude.
- Grid search tries every combination of a fixed set of values per parameter, so cost multiplies across dimensions.
- Random search samples configurations independently from distributions over the space, so every trial explores a fresh value of every parameter.
- Bayesian optimization fits a surrogate model (often a Gaussian process) to past trial scores and picks the next point by an acquisition function balancing exploration and exploitation.
- Score each trial with cross-validation or a fixed validation split, and keep the test set untouched until the end.
- Early stopping and successive halving (as in Hyperband) kill weak trials early, spending the budget on promising configurations.
- Record every trial's configuration and score so results are reproducible and the search can resume.

## Worked Example

A grid over 3 learning rates, 4 depths, and 5 regularization values needs 3 * 4 * 5 = 60 full training runs, yet it only ever tests 3 distinct learning rates. Random search with the same 60 trials tests 60 distinct values of each parameter. If a configuration in the top 5 percent of the space counts as good, the probability that n random trials hit at least one good configuration is 1 - 0.95^n:

- n = 10 trials: 1 - 0.95^10 = 0.4013, about a 40 percent chance.
- n = 20 trials: 1 - 0.95^20 = 0.6415, about a 64 percent chance.
- n = 60 trials: 1 - 0.95^60 = 0.9539, about a 95 percent chance.

Equivalently, the expected best of n random trials sits at roughly the top 100/(n+1) percent of the space: top 4.76 percent for n = 20 and top 1.64 percent for n = 60. This is why random search usually beats grid search at equal budget when only a few hyperparameters actually matter: grid wastes trials repeating the same values of the important parameter.

## Code Sketch

```csharp
// Probability that n random trials hit the top q fraction.
static double HitProbability(int trials, double q = 0.05) =>
    1.0 - Math.Pow(1.0 - q, trials);
// HitProbability(10) = 0.4013
// HitProbability(20) = 0.6415
// HitProbability(60) = 0.9539

// Sample a learning rate log-uniformly in [1e-4, 1e-1].
static double SampleLogUniform(Random rng, double lo, double hi) =>
    Math.Exp(rng.NextDouble() * (Math.Log(hi) - Math.Log(lo)) + Math.Log(lo));
```

- Tuning on the validation set repeatedly overfits it; use nested cross-validation or a final untouched test set for honest estimates.
- Bayesian optimization shines when each trial is expensive and the space is low-dimensional; for cheap trials, random search plus early stopping is hard to beat.
- Search ranges matter more than strategy: a learning-rate range that excludes the optimum dooms every method.

## Key Takeaways

- Grid search cost multiplies across parameters and repeats values; random search explores every parameter on every trial.
- With 60 random trials there is about a 95 percent chance of hitting a top-5-percent configuration.
- Bayesian optimization uses past results to choose trials and suits expensive evaluations.
- Log-scale sampling, early stopping, and an untouched test set are essential hygiene.
