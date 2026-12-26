# Adam Optimizer

Adam (Adaptive Moment Estimation) is the default optimizer for training
neural networks. Plain gradient descent uses one learning rate for every
parameter; Adam instead keeps a running average of each parameter's
gradient (the first moment) and of its squared gradient (the second
moment), giving every parameter its own effective step size. Parameters
with consistently large gradients get smaller relative steps, parameters
with small or sparse gradients get larger ones, and momentum smooths the
direction. It usually works well with little tuning, which is why it is
the first thing most practitioners reach for.

## How It Works

At step t with gradient g, for each parameter:

- m ← β1·m + (1 − β1)·g  (first moment, β1 = 0.9)
- v ← β2·v + (1 − β2)·g²  (second moment, β2 = 0.999)
- Bias correction: m̂ = m / (1 − β1^t), v̂ = v / (1 − β2^t)
- Update: w ← w − lr · m̂ / (√v̂ + ε), with ε ≈ 1e-8

The bias correction exists because m and v start at 0, so early averages
are dragged toward zero; dividing by (1 − β^t) undoes exactly that
shrinkage. Because m̂/√v̂ is roughly a signal-to-noise ratio of the
gradient, the step size stays near lr in magnitude regardless of the
gradient's scale — Adam is approximately scale-invariant.

## Worked Example

Minimize f(w) = (w − 2)² starting at w = 0, with lr = 0.1, β1 = 0.9,
β2 = 0.999. The gradient is g = 2(w − 2).

Step 1: g = −4. m = 0.1·(−4) = −0.4; v = 0.001·16 = 0.016.
Bias correction: m̂ = −0.4 / (1 − 0.9) = −4; v̂ = 0.016 / (1 − 0.999) = 16.
Update: w ← 0 − 0.1·(−4)/(√16) = 0 + 0.1 = 0.1. Without bias correction
the step would have been 0.1·0.4/√0.016 ≈ 0.316 — over 3× too large,
purely from the zero initialization.

Step 2: g = 2(0.1 − 2) = −3.8. m = 0.9·(−0.4) + 0.1·(−3.8) = −0.74;
v = 0.999·0.016 + 0.001·14.44 = 0.030424.
m̂ = −0.74 / (1 − 0.81) ≈ −3.894737; v̂ = 0.030424 / (1 − 0.999²)
≈ 15.219610, √v̂ ≈ 3.901232.
Update: w ← 0.1 + 0.1·3.894737/3.901232 ≈ 0.1 + 0.099834 = 0.199834.

Step 3 similarly gives w ≈ 0.299377. Notice the pattern: while the
gradient keeps pointing the same way, Adam moves almost exactly lr per
step (0.1, 0.0998, 0.0995, …) even though the gradient magnitude is
shrinking from 4 toward 3.6 — the normalization by √v̂ cancels the scale.

```csharp
// One Adam step for a single parameter; m, v, t persist across steps.
static double AdamStep(double w, double g, ref double m, ref double v, int t,
                       double lr = 0.1, double beta1 = 0.9, double beta2 = 0.999)
{
    m = beta1 * m + (1 - beta1) * g;
    v = beta2 * v + (1 - beta2) * g * g;
    double mHat = m / (1 - Math.Pow(beta1, t));
    double vHat = v / (1 - Math.Pow(beta2, t));
    return w - lr * mHat / (Math.Sqrt(vHat) + 1e-8);
}
// f(w) = (w-2)^2 from w = 0: steps give 0.1, 0.199834, 0.299377, ...
```

## When to Use and Pitfalls

Use Adam as the default for deep networks, sparse gradients (embeddings),
and noisy objectives; well-tuned SGD with momentum can still generalize
slightly better on some vision tasks. Pitfalls: the learning rate still
matters most — Adam is not tuning-free; weight decay should be decoupled
(AdamW) rather than added to the gradient, where the √v̂ scaling distorts
it; and because steps stay near lr even as gradients shrink, Adam can
oscillate around a minimum unless the learning rate is decayed.

## Key Takeaways

- Adam tracks m (mean gradient) and v (mean squared gradient) per
  parameter, with bias correction for the zero start.
- On (w − 2)² from w = 0 with lr = 0.1, steps land at 0.1, 0.199834,
  0.299377 — almost exactly lr per step.
- Skipping bias correction would make the first step ≈ 0.316 instead of
  0.1.
- Prefer AdamW for weight decay, and decay the learning rate near the end.
