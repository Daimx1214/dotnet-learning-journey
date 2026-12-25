# AdaBoost

AdaBoost (adaptive boosting) builds a strong classifier out of many weak
ones, usually decision stumps: trees with a single split. Instead of training
all the stumps independently, it trains them one after another, and after each
round it increases the weight of the examples the current stump got wrong.
The next stump is therefore forced to pay more attention to the hard cases.
The final prediction is a weighted vote, where stumps that performed better
get a larger say. The idea is simple but powerful: a learner that is only
slightly better than guessing, repeated with reweighted data, can combine
into a classifier with very low training error.

## How It Works

Every training example starts with weight 1/n. In each round, a weak learner
is fitted to the weighted data and its weighted error rate err is measured:
the total weight of the misclassified examples. The learner's vote weight is
alpha = 0.5 * ln((1 - err) / err). A stump with err below 0.5 gets a positive
alpha, and the smaller the error, the larger alpha grows. Then each example's
weight is multiplied by exp(-alpha) if it was classified correctly and by
exp(+alpha) if it was wrong, and all weights are renormalized to sum to 1.
After T rounds, the prediction for a new point is the sign of
sum over rounds of alpha_t * h_t(x), where h_t(x) is +1 or -1. This procedure
can be shown to minimize the exponential loss, which is why the weight update
has that exponential shape.

## Worked Example

Take n = 10 examples, so each starts with weight 0.1. Suppose the first stump
misclassifies 2 of them. The weighted error is err = 2 * 0.1 = 0.2, so

alpha = 0.5 * ln(0.8 / 0.2) = 0.5 * ln(4) ≈ 0.693.

Now update the weights. Each correctly classified example is multiplied by
exp(-0.693) = 0.5, so its weight becomes 0.1 * 0.5 = 0.05. Each wrong example
is multiplied by exp(0.693) = 2.0, so its weight becomes 0.1 * 2.0 = 0.2.
The weights now sum to 8 * 0.05 + 2 * 0.2 = 0.8, so renormalizing divides
everything by 0.8: correct examples end at 0.0625 each and wrong ones at
0.25 each. The two mistakes now carry half of the total weight
(2 * 0.25 = 0.5), so the next stump cannot ignore them: a stump that still
misses both already has weighted error 0.5 and would earn alpha = 0. That
pressure is exactly how boosting focuses on the boundary cases.

```csharp
// One AdaBoost round: given per-example weights and stump predictions,
// compute alpha and return the renormalized weights for the next round.
static double AdaBoostRound(double[] weights, int[] y, int[] pred)
{
    double err = 0;
    for (int i = 0; i < y.Length; i++)
        if (pred[i] != y[i]) err += weights[i];

    double alpha = 0.5 * Math.Log((1 - err) / err);

    double sum = 0;
    for (int i = 0; i < y.Length; i++)
    {
        weights[i] *= Math.Exp(pred[i] == y[i] ? -alpha : alpha);
        sum += weights[i];
    }
    for (int i = 0; i < y.Length; i++) weights[i] /= sum;
    return alpha;
}
```

## Complexity and Pitfalls

Training T stumps over n examples with d features costs roughly O(T * n * d)
if each stump search scans every feature, and prediction is O(T). The main
pitfall is noise: because AdaBoost keeps raising the weight of mistakes, a
mislabeled example or an outlier can dominate later rounds and distort the
model, so it is more sensitive to label noise than bagging-style methods.
The weak learner must beat chance on the weighted data (err < 0.5); if it
cannot, alpha is zero or negative and boosting stalls. AdaBoost also tends to
produce poorly calibrated probabilities, since the vote margin is not a true
probability. Finally, with very deep trees instead of stumps it can overfit
quickly, so the weak learner is deliberately kept weak.

## Key Takeaways

- AdaBoost trains weak learners sequentially, reweighting examples so each
  new learner focuses on previous mistakes.
- A learner's vote weight is alpha = 0.5 * ln((1 - err) / err); in the
  example err = 0.2 gave alpha ≈ 0.693.
- After one round, correct examples dropped to weight 0.0625 and the two
  mistakes rose to 0.25 each, half the total weight.
- It is fast and accurate on clean data but sensitive to label noise and
  outliers, because mistakes are never forgotten.
