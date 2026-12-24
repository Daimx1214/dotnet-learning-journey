# Newton's Method

Newton's method finds a root of f(x) = 0 by repeatedly replacing the curve
with its tangent line and jumping to where that line crosses zero. From a
guess x, the next guess is x - f(x) / f'(x). Near a simple root the error
roughly squares at every step (quadratic convergence), so the number of
correct digits doubles each iteration. It is the engine inside many
calculators' square-root keys and a core step in nonlinear solvers and
optimization (where it is applied to the gradient to find a minimum).

## How It Works

Pick a starting point x0, evaluate f and its derivative f' there, and iterate
x_{n+1} = x_n - f(x_n) / f'(x_n) until |f(x)| or the step size is below a
tolerance. For f(x) = x^2 - 2 the update simplifies to the Babylonian rule
x_{n+1} = (x_n + 2 / x_n) / 2: average the guess with 2 divided by the guess.
Each iteration costs one f and one f' evaluation, so the method shines when
derivatives are cheap or available analytically.

## Worked Example

Find sqrt(2) ≈ 1.4142135624 starting from x0 = 1.5:

- x0 = 1.5000000000, error ≈ 8.58e-2
- x1 = (1.5 + 2/1.5) / 2 = 1.4166666667, error ≈ 2.45e-3
- x2 = 1.4142156863, error ≈ 2.12e-6
- x3 = 1.4142135624, error ≈ 1.6e-12

Three iterations take the error from about 0.086 to about 1.6e-12. Notice the
pattern: 2.45e-3 squared is about 6e-6, close to the next error 2.12e-6, and
squaring again gives roughly 4.5e-12, the same order as 1.6e-12. That is
quadratic convergence in action.

```csharp
static double Newton(Func<double, double> f, Func<double, double> df,
                     double x, double tol = 1e-12, int maxIters = 50)
{
    for (int i = 0; i < maxIters; i++)
    {
        double fx = f(x);
        if (Math.Abs(fx) < tol) return x;
        double slope = df(x);
        if (Math.Abs(slope) < 1e-14)
            throw new InvalidOperationException("Derivative too small.");
        x -= fx / slope;
    }
    return x;
}

// Newton(x => x * x - 2, x => 2 * x, 1.5) returns about 1.4142135624.
```

## Complexity and Pitfalls

Convergence is only guaranteed near the root. A poor starting guess can
diverge, cycle forever (f(x) = x^3 - 2x + 2 cycles between 0 and 1), or hit a
near-zero derivative and shoot off to a huge value. Multiple roots converge
only linearly, not quadratically. Safeguards used in practice: bracket the
root and fall back to bisection when a Newton step leaves the bracket
(Newton-bisection hybrid), cap the step size, and check both |f(x)| and the
step length before declaring convergence. When f' is unavailable, the secant
method approximates it from the last two points at slightly slower
(superlinear, order about 1.618) convergence.

## Key Takeaways

- Iterate x - f(x)/f'(x): follow the tangent line to its zero crossing.
- Near a simple root the error squares each step; sqrt(2) went from error
  8.58e-2 to 1.6e-12 in three iterations from x0 = 1.5.
- Bad starts can diverge or cycle, and tiny derivatives explode the step.
- Bracket-and-fallback hybrids keep Newton's speed with bisection's safety.
