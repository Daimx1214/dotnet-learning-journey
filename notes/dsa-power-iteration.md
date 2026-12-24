# Power Iteration

Power iteration finds the dominant eigenvalue and eigenvector of a matrix —
the eigenvalue largest in absolute value — by repeatedly multiplying a vector
by the matrix and renormalizing. Each multiplication stretches the component
along the dominant eigenvector by λ₁ and every other component by its smaller
eigenvalue, so the vector steadily aligns with the dominant eigenvector. It
is the algorithm behind PageRank, where the dominant eigenvector of the web's
link matrix ranks pages, and it only needs matrix-vector products, so it
works on huge sparse matrices that could never be factored.

## How It Works

Start with a random unit vector x. Repeat: y = Ax, then x = y/||y||. The
norm ||y|| before normalization, or better the Rayleigh quotient xᵀAx for
unit x, estimates λ₁. Convergence is linear with ratio |λ₂/λ₁|: the error
shrinks by roughly that factor each iteration, so a well-separated dominant
eigenvalue converges in a handful of steps while a close pair crawls.
Variants fix the weak spots. Shifted iteration applies power iteration to
A - σI to target eigenvalues near a shift σ. Inverse iteration multiplies by
(A - σI)⁻¹ instead (solving a linear system each step), converging very fast
to the eigenvector whose eigenvalue is closest to σ — the standard way to
refine an approximate eigenvalue. Rayleigh quotient iteration updates the
shift each step and converges cubically for symmetric matrices.

## Worked Example

Take A = [[2, 1], [1, 2]], whose eigenvalues are 3 and 1 with dominant
eigenvector (1/√2, 1/√2) ≈ (0.707, 0.707). Start from x₀ = (1, 0).
Iteration 1: Ax₀ = (2, 1), norm √5 ≈ 2.236, x₁ ≈ (0.894, 0.447), Rayleigh
quotient 2.800. Iteration 2: x₂ ≈ (0.781, 0.625), quotient ≈ 2.976.
Iteration 3: x₃ ≈ (0.733, 0.680), quotient ≈ 2.997. Iteration 4:
x₄ ≈ (0.716, 0.698), quotient ≈ 3.000. The vector is visibly converging to
(0.707, 0.707) and the quotient to λ₁ = 3. The convergence ratio is
|λ₂/λ₁| = 1/3, so the unwanted component shrinks about threefold per step,
matching the rapid approach above. Starting exactly along the other
eigenvector, (0.707, -0.707), would be the pathological case: the dominant
component is zero and iteration stays there, which is why random starts are
used (rounding error would eventually rescue it in practice).

```csharp
// Dominant eigenpair by power iteration; A given as a matvec delegate
// so sparse or implicit matrices work unchanged.
static (double Lambda, double[] X) PowerIteration(
    Func<double[], double[]> matVec, int n, int iters)
{
    var rng = new Random(42);
    var x = Enumerable.Range(0, n).Select(_ => rng.NextDouble()).ToArray();
    double norm = Math.Sqrt(x.Sum(v => v * v));
    x = x.Select(v => v / norm).ToArray();
    double lambda = 0;
    for (int i = 0; i < iters; i++)
    {
        var y = matVec(x);
        lambda = x.Zip(y, (a, b) => a * b).Sum();  // Rayleigh quotient
        norm = Math.Sqrt(y.Sum(v => v * v));
        x = y.Select(v => v / norm).ToArray();
    }
    return (lambda, x);
}
```

## Complexity and Pitfalls

Each iteration costs one matrix-vector product: O(n²) dense, O(nnz) sparse.
Pitfalls: if two eigenvalues tie for largest magnitude (λ and -λ, common in
bipartite graphs), the vector oscillates instead of converging — shift or
use a subspace method; convergence is slow when |λ₂/λ₁| is near 1; the
method finds only one eigenpair, so deflation (subtracting λ₁x₁x₁ᵀ) or block
iteration is needed for more; and forgetting to normalize each step overflows
or underflows quickly. For non-symmetric matrices the dominant eigenvalue can
be a complex pair, which plain real iteration cannot represent.

## Key Takeaways

- Repeatedly apply A and normalize; the vector aligns with the dominant
  eigenvector and the Rayleigh quotient estimates λ₁.
- Error shrinks by about |λ₂/λ₁| per iteration — 1/3 in the example, where
  four steps bring the quotient to ≈ 3.000.
- Only matrix-vector products are needed, so it scales to huge sparse
  matrices (PageRank).
- Shifts and inverse iteration target interior eigenvalues; ties in
  magnitude break plain iteration.
