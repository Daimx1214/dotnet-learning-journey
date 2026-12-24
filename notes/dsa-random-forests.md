# Random Forests

A random forest is an ensemble of decision trees, each trained on a bootstrap
sample of the data with randomness injected into the splits, whose predictions
are combined by majority vote (classification) or averaging (regression).
Individual deep trees have low bias but high variance: they fit the training
data closely yet swing wildly with small data changes. Averaging many
decorrelated trees cancels much of that variance while keeping the bias low,
which is why random forests are a strong, low-tuning baseline for tabular
data.

## How It Works

Two sources of randomness decorrelate the trees. First, bagging: each tree is
trained on a bootstrap sample, n examples drawn with replacement from the n
training examples. Second, feature subsampling: at each split, only a random
subset of features is considered — commonly √p of p features for
classification, p/3 for regression — so strong features do not dominate every
tree identically. Trees are typically grown deep without pruning. Because a
bootstrap sample leaves out about 36.8% of examples, each tree has
out-of-bag (OOB) examples it never saw; predicting those and aggregating gives
an OOB error estimate that behaves like cross-validation for free. The same
machinery yields feature-importance scores, either from impurity decrease or
from how much OOB accuracy drops when a feature is permuted.

## Worked Example

Why does averaging help? If B trees each have prediction variance σ² and
pairwise correlation ρ, the variance of their average is
ρσ² + (1 - ρ)σ²/B. Take σ² = 1 and ρ = 0.3: with B = 10 trees the variance
is 0.3 + 0.7/10 = 0.37, and with B = 100 it is 0.3 + 0.7/100 = 0.307,
versus 1.0 for a single tree. Notice the floor: no number of trees pushes
variance below ρσ² = 0.3, which is exactly why feature subsampling matters —
it lowers ρ. For the OOB fraction, an example is left out of a bootstrap
sample of n = 100 with probability (1 - 1/100)¹⁰⁰ ≈ 0.366, approaching
e⁻¹ ≈ 0.368 as n grows. And with p = 16 features, each split considers about
√16 = 4 randomly chosen features.

```csharp
// Majority vote over trees; each tree is a delegate predicting a class.
static int PredictForest(Func<double[], int>[] trees, double[] x)
{
    var votes = new Dictionary<int, int>();
    foreach (var tree in trees)
    {
        int label = tree(x);
        votes[label] = votes.GetValueOrDefault(label) + 1;
    }
    return votes.MaxBy(kv => kv.Value).Key;
}

// Features considered per split for classification.
static int FeaturesPerSplit(int p) => Math.Max(1, (int)Math.Sqrt(p));
```

## Complexity and Pitfalls

Training B trees costs roughly B times a single tree, but trees are
independent, so training and prediction parallelize perfectly. Prediction is
O(B · depth). Pitfalls: forests cannot extrapolate — regression predictions
stay inside the range of training targets, so trend forecasting fails;
impurity-based feature importance is biased toward high-cardinality features,
so prefer permutation importance; and probability estimates from vote
fractions are poorly calibrated without extra work. Forests also use more
memory and predict slower than a single model, and on some tabular problems
gradient boosting beats them, at the cost of more tuning.

## Key Takeaways

- Bagging plus per-split feature subsampling decorrelates deep trees;
  averaging then cuts variance toward the ρσ² floor.
- With σ² = 1, ρ = 0.3, B = 100, ensemble variance is 0.307 versus 1.0 for
  one tree.
- About 36.8% of examples are out-of-bag per tree, giving a free error
  estimate.
- Strong default for tabular data, but no extrapolation and slower,
  heavier predictions than a single tree.
