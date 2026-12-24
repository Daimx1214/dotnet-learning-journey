# Logistic Regression

Logistic regression is a linear model for binary classification. It computes
a score z = w·x + b from the features, then squashes it through the sigmoid
function σ(z) = 1 / (1 + e^-z) to get a probability between 0 and 1. The
prediction is class 1 when the probability is at least 0.5, which is exactly
when z ≥ 0, so the decision boundary is the hyperplane w·x + b = 0. Despite
the name, it is a classification algorithm, and it is often the first model to
try because it is fast, well calibrated, and easy to interpret: each weight
says how the log-odds of class 1 change per unit of that feature.

## How It Works

Training minimizes the log loss (binary cross-entropy). For one example with
label y ∈ {0, 1} and predicted probability p, the loss is
-(y ln p + (1 - y) ln(1 - p)). This punishes confident wrong answers heavily:
predicting p = 0.01 when y = 1 costs -ln(0.01) ≈ 4.61, while p = 0.5 costs
only 0.69. The gradient has a beautifully simple form: for the weights it is
(p - y)·x, and for the bias it is (p - y). Gradient descent (or a solver like
L-BFGS) repeatedly steps the weights against this gradient, usually with an
L2 penalty λ||w||² added to keep weights small and reduce overfitting. There
is no closed-form solution, but the loss is convex, so optimization reliably
finds the global minimum.

## Worked Example

Take w = (0.5, -1.0), b = 0.1, and a point x = (2, 1) with true label y = 1.
The score is z = 0.5·2 - 1.0·1 + 0.1 = 0.1, so p = σ(0.1) ≈ 0.525. The model
leans toward class 1, correctly, but is barely confident. The log loss is
-ln(0.525) ≈ 0.644. The gradient with respect to w is
(p - y)·x = (-0.475)·(2, 1) = (-0.950, -0.475), and with respect to b it is
-0.475. A gradient step with learning rate 0.1 would move w to
(0.5 + 0.095, -1.0 + 0.0475) = (0.595, -0.9525), increasing the score for
similar points. The decision boundary here is 0.5x₁ - x₂ + 0.1 = 0, i.e.
x₂ = 0.5x₁ + 0.1; points below that line are classified as class 1.

```csharp
static double Sigmoid(double z) => 1.0 / (1.0 + Math.Exp(-z));

// One gradient-descent step on log loss, with L2 penalty lambda.
static void TrainStep(double[] w, ref double b, double[] x, int y,
                      double lr, double lambda)
{
    double z = b;
    for (int i = 0; i < w.Length; i++) z += w[i] * x[i];
    double p = Sigmoid(z);
    double err = p - y;                    // gradient factor
    for (int i = 0; i < w.Length; i++)
        w[i] -= lr * (err * x[i] + lambda * w[i]);
    b -= lr * err;
}
```

## Complexity and Pitfalls

Prediction is O(d) per example; each training epoch over n examples is O(n·d).
Pitfalls: features on wildly different scales make gradient descent converge
slowly, so standardize them; perfectly separable data sends weights toward
infinity, which the L2 penalty prevents; and the model only draws a straight
boundary, so non-linear patterns need feature engineering (polynomial terms,
interactions) or a different model. Class imbalance also matters: with 1%
positives, accuracy is meaningless and the 0.5 threshold should be tuned.

## Key Takeaways

- Logistic regression outputs a probability via the sigmoid of a linear
  score; the decision boundary is the hyperplane w·x + b = 0.
- Log loss gradient is simply (p - y)·x, and the loss is convex, so training
  reliably finds the global optimum.
- In the example, z = 0.1 gives p ≈ 0.525 and log loss ≈ 0.644 for y = 1.
- Standardize features, use L2 regularization, and tune the threshold for
  imbalanced data.
