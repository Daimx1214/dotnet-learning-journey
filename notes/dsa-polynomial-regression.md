# Polynomial Regression

Polynomial regression models a curved relationship by adding powers of the
input as extra features: instead of y = b0 + b1 x, it fits
y = b0 + b1 x + b2 x^2, or higher degrees. Despite the curve, it is still
linear regression in the coefficients, so the same least-squares machinery,
regularization, and diagnostics apply; only the feature construction
changes. It is a quick way to capture smooth non-linearity with one or two
variables, and a classic illustration of the bias-variance trade-off, because
raising the degree steadily moves the model from underfitting to
overfitting.

## How It Works

For degree d, each input x is expanded into the feature vector
[1, x, x^2, ..., x^d], and ordinary least squares (or ridge) finds the
coefficients. Degree 1 is a straight line, degree 2 a parabola, degree 3 an
S-shaped cubic that can have two turning points. In general a degree-d
polynomial can bend up to d - 1 times. With d + 1 coefficients, a polynomial
can pass exactly through any d + 1 points, which is precisely the danger:
training error can be driven to zero while the curve wiggles wildly between
and beyond the data points. Two practical defenses are keeping the degree
low (2 or 3 usually suffices) and adding ridge regularization on the
coefficients. Features should also be centered or scaled, because x^3 for
x in the hundreds produces astronomically larger columns than x itself and
makes the normal equations numerically unstable. Degree selection belongs to
cross-validation, never to training error.

## Worked Example

Take the points (0, 1), (1, 2), (2, 5), (3, 10). A degree-1 fit gives slope
3 and intercept 0, i.e. y = 3x, predicting 0, 3, 6, 9. The errors are
1, -1, -1, 1, so the sum of squared errors is 1 + 1 + 1 + 1 = 4. The pattern
in those errors, positive at the ends and negative in the middle, is the
signature of missed curvature. A degree-2 fit finds y = x^2 + 1, which
predicts 1, 2, 5, 10 exactly, SSE = 0. Now extrapolate to x = 4: the line
predicts 12, the parabola predicts 4^2 + 1 = 17. If the true relationship
really is x^2 + 1, the parabola is right and the line is badly wrong; but
nothing in the training data alone proves the curve keeps rising that way
outside the observed range. That gap between interpolation, where the fit is
supported by nearby data, and extrapolation, where the polynomial's tail
behavior takes over, is the central risk. A degree-3 fit through these four
points would also hit SSE = 0 but with a different tail, showing that zero
training error does not identify a unique curve.

```csharp
// Expand x into polynomial features [1, x, x^2, ..., x^degree],
// then ordinary least squares on these features does the rest.
static double[] PolynomialFeatures(double x, int degree)
{
    var features = new double[degree + 1];
    double power = 1.0;
    for (int i = 0; i <= degree; i++)
    {
        features[i] = power;
        power *= x;
    }
    return features;
}

// PolynomialFeatures(3, 2) => [1, 3, 9]; with weights [1, 0, 1] gives 10.
```

## Complexity and Pitfalls

Fitting costs the same as linear regression with d + 1 features, O(n d^2) to
form the normal equations and O(d^3) to solve, trivial for low degrees. The
pitfalls are statistical. High-degree polynomials oscillate between points
(Runge's phenomenon), especially near the edges of the data. Extrapolation
is treacherous because the highest-degree term dominates outside the
training range and rockets to plus or minus infinity. Unscaled inputs cause
severe multicollinearity, since x, x^2, and x^3 are highly correlated, which
makes individual coefficients unstable and hard to interpret even when
predictions inside the range are fine; centering x before expanding helps.
For genuinely wiggly relationships, splines, which stitch low-degree pieces
together, behave far better than one global high-degree polynomial.

## Key Takeaways

- Polynomial regression adds powers of x as features and fits them with
  ordinary least squares; it is linear in the coefficients, curved in x.
- On (0,1), (1,2), (2,5), (3,10), the line y = 3x has SSE = 4 while the
  parabola y = x^2 + 1 fits exactly with SSE = 0.
- At x = 4 the line predicts 12 and the parabola 17; extrapolation is where
  polynomial tails can mislead badly.
- Keep the degree low, center or scale x, consider ridge, and choose the
  degree by cross-validation rather than training error.
