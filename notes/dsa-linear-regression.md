# Linear Regression

Linear regression fits a straight line (or hyperplane) to data by minimizing
the sum of squared residuals, the vertical gaps between observed values and
the line's predictions. It is the simplest supervised learning model and the
foundation under much of statistics and machine learning: it is fast,
interpretable (each coefficient says how the prediction moves when its
feature grows by one unit), and often a strong baseline before reaching for
anything fancier.

## How It Works

For one feature, predict y = m x + c and minimize
SSE = sum (y_i - m x_i - c)^2. Setting the partial derivatives to zero gives
the normal equations, whose solution is m = Sxy / Sxx in centered form, or
equivalently m = (n sum(xy) - sum(x) sum(y)) / (n sum(x^2) - sum(x)^2) with
c = mean(y) - m mean(x). For many features, stack the data into a design
matrix X (with a column of ones for the intercept) and solve
(X^T X) w = X^T y. When features are numerous or X^T X is ill-conditioned,
gradient descent on the SSE, or better its closed-form cousins via QR/SVD,
is preferred; gradient descent also extends naturally to regularized and
online variants.

## Worked Example

Fit a line to (1, 2), (2, 4), (3, 5), (4, 8). The sums are n = 4,
sum(x) = 10, sum(y) = 19, sum(x^2) = 30, sum(xy) = 2 + 8 + 15 + 32 = 57.

- Slope m = (4*57 - 10*19) / (4*30 - 100) = (228 - 190) / 20 = 38/20 = 1.9.
- Intercept c = 19/4 - 1.9 * (10/4) = 4.75 - 4.75 = 0.

So the fitted line is y = 1.9x. Predictions are 1.9, 3.8, 5.7, 7.6 against
actual 2, 4, 5, 8, giving residuals 0.1, 0.2, -0.7, 0.4 and
SSE = 0.01 + 0.04 + 0.49 + 0.16 = 0.70. The residuals sum to zero, as they
always do when the model includes an intercept. Predicting at x = 5 gives
y = 9.5, though extrapolation beyond the data range deserves caution.

```csharp
static (double Slope, double Intercept) FitLine(double[] x, double[] y)
{
    int n = x.Length;
    double sx = 0, sy = 0, sxx = 0, sxy = 0;
    for (int i = 0; i < n; i++)
    {
        sx += x[i]; sy += y[i];
        sxx += x[i] * x[i]; sxy += x[i] * y[i];
    }
    double denom = n * sxx - sx * sx;
    double slope = (n * sxy - sx * sy) / denom;
    double intercept = (sy - slope * sx) / n;
    return (slope, intercept);
}

// FitLine({1,2,3,4}, {2,4,5,8}) returns (1.9, 0.0).
```

## Complexity and Pitfalls

The one-feature fit is O(n); the normal equations for p features cost
O(n p^2 + p^3), while each gradient-descent epoch is O(n p). Pitfalls:
outliers pull the line hard because residuals are squared, so consider
robust losses when data is dirty; strongly correlated features make X^T X
near-singular and coefficients unstable, which ridge regression (adding
lambda I) fixes; unscaled features slow gradient descent badly, so
standardize first; and a linear model cannot capture curved relationships
unless features are transformed (polynomial terms, logs). Finally, a good
in-sample SSE does not imply the line generalizes: check residuals for
patterns and validate on held-out data.

## Key Takeaways

- Least squares minimizes the sum of squared residuals; the normal equations
  give the closed-form optimum.
- The example data fits y = 1.9x with SSE 0.70 and residuals summing to zero.
- Gradient descent trades the closed form for scalability to many features.
- Watch outliers, collinearity (use ridge), feature scaling, and
  extrapolation beyond the training range.
