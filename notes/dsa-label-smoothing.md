# Label Smoothing

Label smoothing replaces hard one-hot training targets with softer probability distributions. Instead of demanding that the model output probability 1 for the correct class and 0 for everything else, it asks for slightly less than 1 on the correct class and a small share spread over the other classes. This discourages overconfident predictions and often improves generalisation and calibration.

## How It Works

- With `K` classes and smoothing amount `eps` (often `0.1`), the smoothed target for the true class is `(1 - eps) + eps / K`.
- Every other class gets target `eps / K`, so the targets still sum to 1.
- The loss is ordinary cross-entropy against this soft target: `-sum over classes of target_c * log(p_c)`.
- With hard targets, cross-entropy keeps decreasing as the true-class logit grows without bound, which pushes the model towards extreme confidence even on training examples it already gets right.
- With smoothed targets, the loss is minimised when the prediction matches the soft target, so there is a finite optimum and no reward for pushing confidence past it.
- The trade-off: the model's raw probabilities are no longer trained to be true class probabilities, and smoothing can hurt when a downstream step needs well-calibrated confidence or when labels are already noisy in a structured way. It also discards any information about which wrong classes are "closer" than others, since all non-true classes get equal share.

## Worked Example

Take `K = 5` classes, `eps = 0.1`, and suppose class 0 is correct.

- Smoothed target for class 0: `(1 - 0.1) + 0.1 / 5 = 0.9 + 0.02 = 0.92`.
- Each other class: `0.1 / 5 = 0.02`.
- Target vector: `[0.92, 0.02, 0.02, 0.02, 0.02]`, which sums to `1.0`.

Now suppose the model predicts `p = [0.7, 0.1, 0.1, 0.05, 0.05]`.

- Hard-target cross-entropy: `-log(0.7) = 0.3567`.
- Smoothed cross-entropy: `-(0.92*log(0.7) + 0.02*log(0.1) + 0.02*log(0.1) + 0.02*log(0.05) + 0.02*log(0.05))`.
- Term by term that is `0.3281 + 0.0461 + 0.0461 + 0.0599 + 0.0599 = 0.5401`.

The smoothed loss is higher for the same prediction because the model is also penalised for putting too little probability on the non-true classes relative to their `0.02` targets, and it would keep being penalised if it drove those probabilities to zero.

## Code Sketch

```csharp
// Cross-entropy against a label-smoothed target.
double SmoothedLoss(double[] p, int trueClass, double eps = 0.1)
{
    int k = p.Length;
    double loss = 0.0;
    for (int c = 0; c < k; c++)
    {
        double target = eps / k + (c == trueClass ? 1.0 - eps : 0.0);
        loss -= target * Math.Log(p[c]);
    }
    return loss;
}

double[] p = { 0.7, 0.1, 0.1, 0.05, 0.05 };
Console.WriteLine(SmoothedLoss(p, 0).ToString("F4")); // 0.5401
```

Many frameworks expose this directly, for example as a `label_smoothing` argument on the cross-entropy loss, so the manual version is mainly for understanding.

## Key Takeaways

- Label smoothing turns a one-hot target into `(1 - eps) + eps/K` on the true class and `eps/K` elsewhere.
- It removes the incentive for unbounded confidence, which tends to improve generalisation and calibration.
- `eps = 0.1` is a common default; the right value depends on the task and label quality.
- It treats all wrong classes equally, so it adds no knowledge about class similarity.
