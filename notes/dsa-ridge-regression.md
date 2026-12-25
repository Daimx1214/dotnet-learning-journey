# Ridge Regression

Ridge regression is linear regression with an L2 penalty: it adds
lambda * sum of squared coefficients to the usual squared-error objective.
The penalty discourages huge coefficients, which are usually a symptom of
overfitting, especially when features are correlated with each other
(multicollinearity). The result is a model that accepts a little bias in
exchange for much lower variance, and it often predicts better on new data
than plain least squares. Ridge keeps every feature in the model, shrinking
coefficients toward zero without ever quite reaching it.

## How It Works

Ordinary least squares (OLS) minimizes ||y - Xw||^2 and has the closed form
w = (X^T X)^-1 X^T y, which breaks down when X^T X is singular or nearly so.
Ridge minimizes ||y - Xw||^2 + lambda ||w||^2, giving
w = (X^T X + lambda I)^-1 X^T y. Adding lambda to the diagonal makes the
matrix safely invertible and pulls the solution toward zero. Lambda controls
the trade-off: lambda = 0 recovers OLS, and as lambda grows the coefficients
shrink smoothly toward zero, underfitting eventually. Geometrically, ridge
constrains w to lie inside a ball, and the solution is where the loss
contours first touch that ball, which almost never happens on an axis, hence
no exact zeros. Because the penalty treats all coefficients equally, features
must be standardized first, otherwise a feature measured in millimeters is
penalized differently from the same feature in meters. The intercept is
normally not penalized. Lambda is chosen by cross-validation.

## Worked Example

Take a single feature with data x = [1, 2], y = [2, 4], and no intercept, so
the model is y = w x. OLS fits perfectly: w = (1*2 + 2*4) / (1 + 4) = 10/5
= 2, with zero training error. Now add ridge with lambda = 1. The solution
becomes w = sum(x y) / (sum(x^2) + lambda) = 10 / (5 + 1) = 10/6 ≈ 1.667.
Predictions are 1.667 and 3.333 instead of 2 and 4, so the squared error is
(0.333)^2 + (0.667)^2 ≈ 0.111 + 0.444 = 0.556. But the full ridge objective
is error + lambda w^2 = 0.556 + 2.778 = 3.333, which beats the OLS weights
under the same objective: 0 + 1 * 2^2 = 4. That is the trade in miniature:
ridge deliberately accepts 0.556 of training error to keep the coefficient
smaller. The shrinkage is proportional in simple cases: with standardized,
uncorrelated features where X^T X = 10 I and lambda = 5, every OLS coefficient
is scaled by 10 / (10 + 5) = 2/3, so coefficients 6 and -3 become 4 and -2.

```csharp
// Ridge solution for one feature without intercept:
// w = sum(x*y) / (sum(x^2) + lambda). Lambda = 0 gives OLS.
static double RidgeSlope(double[] x, double[] y, double lambda)
{
    double sxy = 0, sxx = 0;
    for (int i = 0; i < x.Length; i++)
    {
        sxy += x[i] * y[i];
        sxx += x[i] * x[i];
    }
    return sxy / (sxx + lambda);
}

// RidgeSlope(new[]{1.0,2.0}, new[]{2.0,4.0}, 1.0) ≈ 1.667
```

## Complexity and Pitfalls

Solving ridge directly costs O(d^3) for d features, the same as OLS, and
gradient methods cost O(n d) per epoch; the penalty also improves numerical
conditioning, so iterative solvers converge more reliably. The main pitfalls:
forgetting to standardize features makes the penalty arbitrary; penalizing
the intercept biases predictions toward zero for no reason; and picking
lambda by training error always selects lambda = 0, so it must come from
validation or cross-validation. Ridge does not perform feature selection, so
with thousands of irrelevant features it spreads small weights across all of
them; lasso or elastic net fits that setting better. Finally, ridge assumes
the relationship is linear in the given features; it fixes variance, not a
wrong functional form.

## Key Takeaways

- Ridge adds lambda * ||w||^2 to the least-squares objective, shrinking
  coefficients toward zero to trade a little bias for much less variance.
- The closed form w = (X^T X + lambda I)^-1 X^T y is always invertible,
  which also tames multicollinearity.
- In the example, OLS slope 2 became ≈ 1.667 at lambda = 1, accepting SSE
  ≈ 0.556 to reduce the penalized objective from 4 to ≈ 3.333.
- Standardize features, leave the intercept unpenalized, and choose lambda
  by cross-validation, never by training error.
