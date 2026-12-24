# Conjugate Gradient Method

Conjugate gradient (CG) solves Ax = b when A is symmetric positive definite
(SPD): A equals its transpose and x^T A x > 0 for every nonzero x. Instead of
inverting A, CG walks through a sequence of search directions that are
conjugate with respect to A, meaning p_i^T A p_j = 0 for i != j. Because the
directions never undo each other's progress, CG reaches the exact solution in
at most n steps in exact arithmetic, and in practice far fewer for large
sparse systems, where it is the workhorse behind finite-element and
machine-learning solvers.

## How It Works

CG minimizes the quadratic f(x) = (1/2) x^T A x - b^T x, whose gradient is
Ax - b, so the minimizer is exactly the solution. Starting from x0 with
residual r0 = b - Ax0 and first direction p0 = r0, each iteration takes the
optimal step along p, then builds the next direction by mixing the new
residual with the old direction. The iterates live in the Krylov subspace
span{r0, A r0, A^2 r0, ...}, and CG picks the best point in that growing
subspace at every step, which is why it converges so much faster than plain
gradient descent (steepest descent), whose zigzag path CG avoids.

## Worked Example

Solve A = [[4, 1], [1, 3]], b = (1, 2), starting from x0 = (0, 0).
Then r0 = p0 = (1, 2) and A p0 = (6, 7).

- Step 1: alpha = (r0.r0) / (p0^T A p0) = 5 / 20 = 0.25.
  x1 = (0.25, 0.5), r1 = r0 - alpha A p0 = (-0.5, 0.25).
  beta = (r1.r1) / (r0.r0) = 0.3125 / 5 = 0.0625.
  p1 = r1 + beta p0 = (-0.4375, 0.375).
- Step 2: A p1 = (-1.375, 0.6875), so
  alpha = 0.3125 / 0.859375 = 4/11 ≈ 0.3636.
  x2 = x1 + alpha p1 ≈ (0.0909, 0.6364), and r2 = (0, 0).

Two steps for a 2x2 system, as promised, and x = (1/11, 7/11) checks out:
4/11 + 7/11 = 1 and 1/11 + 21/11 = 2.

```csharp
static double[] ConjugateGradient(double[,] a, double[] b, double tol)
{
    int n = b.Length;
    var x = new double[n];
    var r = (double[])b.Clone();          // r = b - A x, x starts at 0
    var p = (double[])r.Clone();
    double rsOld = Dot(r, r);
    for (int iter = 0; iter < n; iter++)
    {
        double[] ap = Multiply(a, p);
        double alpha = rsOld / Dot(p, ap);
        for (int i = 0; i < n; i++) { x[i] += alpha * p[i]; r[i] -= alpha * ap[i]; }
        double rsNew = Dot(r, r);
        if (Math.Sqrt(rsNew) < tol) break;
        double beta = rsNew / rsOld;
        for (int i = 0; i < n; i++) p[i] = r[i] + beta * p[i];
        rsOld = rsNew;
    }
    return x;
}
```

## Complexity and Pitfalls

Each iteration costs one matrix-vector product, O(nnz) for a sparse matrix,
plus O(n) vector work, and only a few vectors of memory. Convergence speed
depends on the condition number of A: clustered eigenvalues converge fast,
while ill-conditioned systems need preconditioning (replacing A with an
easier M^-1 A) to be practical. CG requires A to be genuinely SPD; applying
it to a non-symmetric or indefinite matrix can break down with division by
zero or negative curvature, in which case GMRES or MINRES is the right tool.
In floating point the residual also drifts from b - Ax over many iterations,
so production codes occasionally recompute it.

## Key Takeaways

- CG solves SPD systems using A-conjugate directions inside a Krylov
  subspace, never forming A^-1.
- Exact in at most n steps; the 2x2 example reached (1/11, 7/11) in 2 steps.
- Cost per iteration is one matrix-vector product, ideal for large sparse A.
- Preconditioning is essential when A is ill-conditioned; non-SPD matrices
  need a different Krylov method.
