# Gradient Boosting

Gradient boosting builds a prediction model as a sum of many small decision
trees, added one at a time. It starts with a constant prediction, usually the
mean of the target, and each new tree is trained not on the target itself but
on the errors the current model is still making. Adding a shrunken version of
that tree nudges every prediction toward the true values. Repeating this
hundreds of times produces a flexible model that can capture non-linear
patterns and feature interactions without any manual feature engineering,
which is why gradient-boosted trees (XGBoost, LightGBM, CatBoost) are so
strong on tabular data.

## How It Works

The name comes from gradient descent in function space. For a loss function
L(y, F(x)), the negative gradient with respect to the current prediction
F(x) tells us which direction to move each prediction. For squared-error
loss, that negative gradient is simply the residual y - F(x). So each round
fits a shallow tree to the residuals, then updates
F(x) := F(x) + lr * tree(x), where lr is a small learning rate such as 0.05
or 0.1. The learning rate (shrinkage) is essential: many small corrections
generalize better than a few large ones. For other losses the same recipe
works with different pseudo-residuals: log loss for classification gives
residuals y - p, and absolute-error loss gives sign(y - F(x)), which makes
the model robust to outliers. Tree depth, number of trees, subsampling rows
or columns, and minimum leaf size are the main controls on overfitting.

## Worked Example

Suppose the targets are y = [3, 5, 9]. The initial model predicts the mean,
F0 = 17 / 3 ≈ 5.667, for everyone. The residuals are
[3 - 5.667, 5 - 5.667, 9 - 5.667] = [-2.667, -0.667, 3.333], and the mean
squared error is (7.111 + 0.444 + 11.111) / 3 ≈ 6.222. Imagine a tree fits
these residuals exactly (possible with deep enough leaves on three points).
With learning rate 0.5, the updated predictions are
F0 + 0.5 * residual = [4.333, 5.333, 7.333]. The new errors are half the old
residuals, [-1.333, -0.333, 1.667], so the MSE drops to exactly one quarter
of its previous value: 6.222 / 4 ≈ 1.556. That factor is (1 - lr)^2, because
every error shrinks by (1 - lr). In practice a shallow tree cannot fit the
residuals exactly, and the learning rate is much smaller, so progress is
gradual, but the mechanism is the same: each tree explains part of what the
previous ensemble missed.

```csharp
// Gradient boosting for squared error: trees fit residuals,
// predictions move by learningRate * tree output each round.
static double[] Boost(double[] y, Func<double[], double[]> fitTree,
                      int rounds, double learningRate)
{
    double mean = y.Average();
    double[] pred = Enumerable.Repeat(mean, y.Length).ToArray();

    for (int round = 0; round < rounds; round++)
    {
        double[] residuals = y.Zip(pred, (actual, p) => actual - p).ToArray();
        double[] correction = fitTree(residuals);
        for (int i = 0; i < y.Length; i++)
            pred[i] += learningRate * correction[i];
    }
    return pred;
}
```

## Complexity and Pitfalls

Training is sequential, so rounds cannot be parallelized (though building one
tree can be). Cost is roughly O(rounds * n * d) for histogram-based
implementations, and prediction walks every tree, O(rounds * depth). The
biggest pitfall is overfitting: too many rounds or too deep trees memorize
the training data, so use a validation set or early stopping to pick the
number of rounds. Learning rate and rounds trade off against each other;
halving the learning rate usually needs about twice the rounds. Categorical
features need encoding (or native support), missing values need a strategy,
and the model extrapolates poorly: trees predict constant values beyond the
training range, so it cannot extend a trend the way a linear model can.

## Key Takeaways

- Gradient boosting adds shallow trees sequentially, each fitted to the
  negative gradient of the loss; for squared error that is the residual.
- Predictions start at the mean and update as F += lr * tree(x); shrinkage
  with a small learning rate is key to generalization.
- In the example, F0 ≈ 5.667 with MSE ≈ 6.222, and one exact-residual tree
  at lr = 0.5 cut the MSE to ≈ 1.556, exactly a factor of (1 - lr)^2.
- Tune rounds with early stopping, keep trees shallow, and remember trees
  cannot extrapolate trends outside the training range.
