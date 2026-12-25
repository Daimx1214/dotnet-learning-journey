# Lasso Regression

Lasso regression is linear regression with an L1 penalty: it adds
lambda * sum of absolute coefficients to the squared-error objective. The
absolute value has a kink at zero, and that kink changes everything compared
with ridge: lasso can shrink coefficients exactly to zero, effectively
removing those features from the model. The result is a sparse, more
interpretable model that does feature selection as a side effect of fitting.
When you suspect only a handful of many features truly matter, lasso is
usually the first tool to reach for.

## How It Works

Lasso minimizes (1/2) ||y - Xw||^2 + lambda ||w||_1. Because the L1 term is
not differentiable at zero, there is no closed-form solution in general;
instead, coordinate descent cycles through the coefficients one at a time,
and each single-coefficient update has a simple form called soft
thresholding. If z is the value a coefficient would take without the penalty
(holding the others fixed), the penalized update is
sign(z) * max(|z| - lambda, 0): shift z toward zero by lambda, and if it
crosses zero, pin it there. Geometrically, the L1 constraint region is a
diamond with corners on the axes, so the loss contours tend to touch it at a
corner, where some coefficients are exactly zero. Like ridge, lasso needs
standardized features so the penalty is fair, and lambda is chosen by
cross-validation. Elastic net mixes L1 and L2 penalties when features are
correlated and pure lasso picks arbitrarily among them.

## Worked Example

Suppose features are standardized and uncorrelated, so the coordinate update
applies directly with lambda = 1. Three candidate coefficients have
unpenalized values z = 3.0, z = 0.6, and z = -2.5. Soft thresholding gives:
for z = 3.0, sign is positive and |z| - lambda = 2.0, so w = 2.0. For
z = 0.6, |z| - lambda = -0.4, which floors at 0, so w = 0: that feature is
dropped from the model entirely. For z = -2.5, w = -(2.5 - 1) = -1.5. Notice
the pattern: every surviving coefficient is shifted toward zero by exactly
lambda, unlike ridge, which scales coefficients proportionally. That constant
shift is also lasso's known bias: even large, genuinely important
coefficients are shrunk by lambda, which is why a common workflow refits an
unpenalized (or ridge) model on just the features lasso selected. As lambda
increases, more coefficients hit zero one by one, tracing a path from the
full OLS model down to the empty model; cross-validation picks the point on
that path with the best held-out error.

```csharp
// Soft thresholding: the coordinate-descent update at the heart of lasso.
// Shifts z toward zero by lambda, pinning it at exactly zero if it crosses.
static double SoftThreshold(double z, double lambda)
{
    if (z > lambda) return z - lambda;
    if (z < -lambda) return z + lambda;
    return 0.0;
}

// SoftThreshold(3.0, 1.0) = 2.0
// SoftThreshold(0.6, 1.0) = 0.0   (feature dropped)
// SoftThreshold(-2.5, 1.0) = -1.5
```

## Complexity and Pitfalls

Coordinate descent is fast in practice, roughly O(n d) per full pass over the
coefficients, and warm starts along the lambda path make cross-validation
cheap. The pitfalls: with highly correlated features, lasso tends to keep one
and zero out the rest almost arbitrarily, which can mislead interpretation;
elastic net or group lasso handles that better. Lasso can select at most n
features when d > n, a real limit in genomics-style problems. The constant
shrinkage biases large coefficients, so predictions can improve by refitting
after selection. Scaling matters just as with ridge, and lambda chosen too
small selects noise features, while too large deletes real signal. Finally,
"selected by lasso" is not proof of causation; correlated proxies get picked
all the time.

## Key Takeaways

- Lasso adds lambda * ||w||_1 to the squared-error objective; the kink at
  zero produces exactly-zero coefficients, so it selects features.
- Coordinate descent updates use soft thresholding:
  w = sign(z) * max(|z| - lambda, 0).
- At lambda = 1, unpenalized values 3.0, 0.6, -2.5 became 2.0, 0, -1.5:
  survivors shift by exactly lambda and weak features drop out.
- Standardize features, tune lambda by cross-validation, and consider
  elastic net when features are strongly correlated.
