# Support Vector Machines

A support vector machine (SVM) finds the separating hyperplane between two
classes that maximizes the margin — the distance from the hyperplane to the
nearest training points on each side. A wide margin means the boundary sits
as far as possible from all the data, which tends to generalize better than a
boundary that merely separates. Only the points touching the margin, the
support vectors, determine the solution; every other point could be removed
without changing the hyperplane.

## How It Works

For a hyperplane w·x + b = 0, the signed distance of a point is
(w·x + b)/||w||. Scaling w and b so the nearest points satisfy
y(w·x + b) = 1 makes the margin width 2/||w||, so maximizing the margin is
minimizing ||w|| subject to yᵢ(w·xᵢ + b) ≥ 1 for all points. Real data is
rarely separable, so slack variables allow violations, penalized by a
parameter C: large C punishes violations hard (narrow margin, low training
error), small C tolerates them (wide margin, more regularization).
Equivalently, training minimizes hinge loss, max(0, 1 - y·f(x)), plus a
||w||² penalty. The dual formulation expresses w as a weighted sum of
training points, and the weights are non-zero only for support vectors. That
form depends on the data only through dot products, which enables the kernel
trick: replace x·z with a kernel K(x, z) such as the RBF kernel
exp(-γ||x - z||²) to get non-linear boundaries, as if the data had been
mapped into a higher-dimensional space where it is separable.

## Worked Example

Class +1 points: (2, 2) and (4, 3). Class -1 points: (1, 1) and (0, 0).
Consider the hyperplane x₁ + x₂ - 3 = 0, so w = (1, 1), b = -3, ||w|| = √2.
Scores f(x) = x₁ + x₂ - 3: (2, 2) gives 1, (4, 3) gives 4, (1, 1) gives -1,
(0, 0) gives -3. The points (2, 2) and (1, 1) sit exactly at y·f(x) = 1, so
they are the support vectors; the other two are beyond the margin and do not
influence the boundary. The margin width is 2/||w|| = 2/√2 ≈ 1.414, and each
support vector is 1/√2 ≈ 0.707 from the line. Hinge loss for a +1 point
scoring f = 0.5 is max(0, 1 - 0.5) = 0.5; scoring f = 1.5 it is 0 (beyond the
margin, no penalty); scoring f = -0.2, on the wrong side, it is 1.2.

```csharp
// Linear SVM decision function and hinge loss for one example.
static double Score(double[] w, double b, double[] x)
{
    double s = b;
    for (int i = 0; i < w.Length; i++) s += w[i] * x[i];
    return s;
}

static double HingeLoss(double[] w, double b, double[] x, int y)
    => Math.Max(0, 1 - y * Score(w, b, x));

// RBF kernel: the kernel trick's workhorse for non-linear boundaries.
static double RbfKernel(double[] x, double[] z, double gamma)
{
    double sq = 0;
    for (int i = 0; i < x.Length; i++) sq += (x[i] - z[i]) * (x[i] - z[i]);
    return Math.Exp(-gamma * sq);
}
```

## Complexity and Pitfalls

Training is roughly O(n²) to O(n³) in the number of examples for kernel SVMs,
so they struggle beyond tens of thousands of points; linear SVMs trained by
gradient descent scale much better. Prediction costs one dot product per
support vector, which can be many. Pitfalls: features must be scaled, since
the margin is geometric; C and γ need tuning (usually by cross-validation),
and bad values overfit or underfit badly; the raw score is not a probability
without extra calibration; and multi-class problems need one-vs-rest or
one-vs-one wrappers.

## Key Takeaways

- SVMs maximize the margin 2/||w||; only support vectors on the margin
  define the boundary.
- In the example, (2, 2) and (1, 1) are support vectors with margin width
  ≈ 1.414.
- Hinge loss max(0, 1 - y·f(x)) plus C trades margin width against
  violations.
- The kernel trick gives non-linear boundaries via dot products in an
  implicit feature space; scale features and tune C and γ.
