# Cross-Validation

Cross-validation estimates how well a model will perform on unseen data by
repeatedly training and testing it on different slices of the data you have.
A single train/test split gives one noisy number that depends heavily on
which examples happened to land in the test set. Cross-validation averages
several such estimates, so model choices (which algorithm, which
hyperparameters) rest on steadier evidence. It is the standard tool for model
selection when data is limited and a large held-out test set is a luxury.

## How It Works

In k-fold cross-validation, the data is shuffled and split into k equal
folds. The model is trained k times; each time, one fold is held out for
testing and the other k - 1 folds are used for training. Every example is
tested exactly once, and the k scores are averaged. Common choices are
k = 5 or k = 10: larger k trains on more data each round (less pessimistic)
but costs more fits and gives more correlated folds. For classification,
stratified folds preserve the class proportions in every fold, which matters
when classes are imbalanced. For time series, plain shuffling leaks the
future into training, so use expanding-window splits where training always
precedes testing. When hyperparameters are tuned with cross-validation and
then the same scores are reported as the expected performance, the estimate
is optimistic; nested cross-validation (an outer loop for evaluation, an
inner loop for tuning) fixes that. Any preprocessing that learns from data,
such as scaling or imputation, must be fitted inside each training fold,
never on the whole dataset beforehand.

## Worked Example

Take 100 examples and k = 5. Each round trains on 80 examples and tests on
the remaining 20, and after 5 rounds every example has been tested once.
Suppose the five fold accuracies are 0.80, 0.85, 0.82, 0.88, and 0.90. The
mean is (0.80 + 0.85 + 0.82 + 0.88 + 0.90) / 5 = 4.25 / 5 = 0.85. The sample
standard deviation of the fold scores is about 0.0412, so the standard error
of the mean is 0.0412 / sqrt(5) ≈ 0.0184. Reporting "0.850 ± 0.018" is far
more honest than quoting the best fold, 0.90, or a single lucky split. It
also tells you how to compare models: a rival averaging 0.86 is within noise
of 0.85, while one averaging 0.90 with similar spread is a genuine
improvement. Note the estimate is slightly pessimistic, because each model
saw only 80 examples while the final model will train on all 100.

```csharp
// k-fold cross-validation: returns the mean score across folds.
static double CrossValidate(int n, int k, Func<int[], int[], double> trainAndScore)
{
    int[] order = Enumerable.Range(0, n).OrderBy(_ => Random.Shared.Next()).ToArray();
    double total = 0;
    for (int fold = 0; fold < k; fold++)
    {
        int[] test = order.Where((_, i) => i % k == fold).ToArray();
        int[] train = order.Where((_, i) => i % k != fold).ToArray();
        total += trainAndScore(train, test);
    }
    return total / k;
}
```

## Complexity and Pitfalls

Cross-validation costs k full training runs, and nested cross-validation
costs k_outer * k_inner runs, which adds up for slow models. The classic
pitfall is leakage: scaling, feature selection, or target encoding fitted on
all data before splitting lets test information bleed into training and
inflates every score. A subtler one is grouped data: if the same patient,
user, or device appears in both train and test folds, the model can memorize
identity instead of learning the pattern, so use group-aware folds. Repeated
rows and near-duplicates cause the same problem. Finally, do not tune dozens
of variants against the same folds and then trust the winning score; that is
selection bias, and a final untouched test set (or nested CV) is the cure.

## Key Takeaways

- k-fold cross-validation trains k models, each tested on a different held
  out fold, and averages the scores for a steadier performance estimate.
- With 100 examples and k = 5, each round trains on 80 and tests on 20, and
  every example is tested exactly once.
- Fold scores 0.80, 0.85, 0.82, 0.88, 0.90 average to 0.85 with standard
  error ≈ 0.018, so small differences between models may be pure noise.
- Fit all preprocessing inside the folds, stratify for imbalanced classes,
  respect time and group structure, and use nested CV when tuning.
