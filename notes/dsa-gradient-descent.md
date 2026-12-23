# Gradient Descent

Gradient descent minimizes a differentiable function by repeatedly stepping in
the direction of steepest decrease: x := x - eta * grad f(x), where eta is the
learning rate. The gradient points uphill, so moving against it reduces f, at
least for a small enough step. It is the engine behind training linear models,
neural networks, and most continuous optimization in machine learning, because
it needs only first derivatives and scales to millions of parameters.

## Learning Rate Behaviour

The learning rate decides everything. Too small and progress crawls; too large
and the iterates overshoot, oscillate, or diverge entirely. For a quadratic
with curvature L (the largest eigenvalue of the Hessian), a fixed rate below
2/L converges, and 1/L is a safe standard choice. Real problems add wrinkles:
ill-conditioned functions have narrow valleys where descent zigzags, which is
why momentum, Adam, and learning-rate schedules exist. In machine learning the
gradient is usually estimated on a mini-batch (stochastic gradient descent),
trading exactness for speed and a useful amount of noise.

## Worked Example

Minimize f(x) = (x - 3)^2, whose gradient is f'(x) = 2(x - 3), starting at
x = 0 with eta = 0.1:

```text
x0 = 0      f = 9
x1 = 0 - 0.1 * 2(0 - 3)     = 0.6     f = 5.76
x2 = 0.6 - 0.1 * 2(0.6 - 3) = 1.08    f = 3.6864
x3 = 1.08 - 0.1 * 2(1.08-3) = 1.464   f = 2.359296
```

Each step multiplies the error (x - 3) by (1 - 2 eta) = 0.8, so after t steps
x = 3(1 - 0.8^t), converging linearly to the optimum x = 3. With eta = 0.5 the
factor is 0 and it lands exactly in one step; with eta = 1.1 the factor is
-1.2, whose magnitude exceeds 1, so the iterates diverge while alternating
signs. That matches the 2/L bound: here L = 2, so eta must stay below 1.

```csharp
static double GradientDescent1D(
    Func<double, double> gradient, double x, double eta, int steps)
{
    for (int i = 0; i < steps; i++)
        x -= eta * gradient(x);
    return x;
}

// GradientDescent1D(x => 2 * (x - 3), 0, 0.1, 3) == 1.464 (approx.)
```

In several dimensions the same loop applies component-wise, with the gradient
vector replacing the scalar derivative.

## Complexity and Pitfalls

Each step costs one gradient evaluation, O(d) for d parameters in typical
models, plus O(d) for the update. Pitfalls: a learning rate that is fine early
can be too large near the optimum, so decay it; unscaled features create
ill-conditioning and slow zigzagging; local minima and saddle points can trap
or stall the iterates in non-convex problems; and stopping criteria matter,
since "gradient is small" can also mean a flat plateau far from any optimum.
Always monitor the loss value itself, not just the step count.

## Key Takeaways

- Step against the gradient: x := x - eta * grad f(x).
- For f(x) = (x - 3)^2 with eta = 0.1 from x = 0, iterates are 0.6, 1.08,
  1.464, shrinking the error by 0.8 each step.
- Convergence needs eta < 2/L; beyond that, iterates diverge.
- Scaling, schedules, and momentum fix the common failure modes.
