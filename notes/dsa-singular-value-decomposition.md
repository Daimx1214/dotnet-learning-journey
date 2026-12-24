# Singular Value Decomposition

The singular value decomposition (SVD) factors any m×n matrix A into
A = U Σ Vᵀ, where U and V have orthonormal columns and Σ is diagonal with
non-negative entries σ₁ ≥ σ₂ ≥ ... called singular values. Geometrically, A
rotates by Vᵀ, stretches each axis by its singular value, then rotates by U.
Unlike eigendecomposition, SVD exists for every matrix, rectangular or not,
which makes it the workhorse behind PCA, recommender systems, image
compression, and least-squares solvers.

## How It Works

The columns of V (right singular vectors) are eigenvectors of AᵀA, the columns
of U (left singular vectors) are eigenvectors of AAᵀ, and σᵢ² are the shared
eigenvalues. Writing A as a sum of rank-1 pieces, A = Σ σᵢ uᵢ vᵢᵀ, shows the
key application: keeping only the top k terms gives the best possible rank-k
approximation to A in Frobenius norm (the Eckart-Young theorem), with error
√(σₖ₊₁² + ... + σᵣ²). Small singular values usually correspond to noise, so
truncating them denoises and compresses at once. SVD also defines the
pseudoinverse A⁺ = V Σ⁺ Uᵀ, where Σ⁺ reciprocates the non-zero singular
values; A⁺b is the minimum-norm least-squares solution of Ax = b, and
treating tiny singular values as zero stabilizes ill-conditioned problems.
The ratio σ₁/σᵣ is the condition number, measuring how much A amplifies
input errors.

## Worked Example

Take A = [[2, 1], [1, 2]]. It is symmetric, so its singular values are the
absolute eigenvalues: 3 and 1, with singular vectors
u₁ = v₁ = (1/√2, 1/√2) ≈ (0.707, 0.707) and u₂ = v₂ = (1/√2, -1/√2).
The rank-1 approximation keeps only the σ₁ term:
3 · u₁v₁ᵀ = 3 · [[0.5, 0.5], [0.5, 0.5]] = [[1.5, 1.5], [1.5, 1.5]].
The error matrix is A minus that, [[0.5, -0.5], [-0.5, 0.5]], whose
Frobenius norm is √(4 · 0.25) = 1 — exactly σ₂, as Eckart-Young promises,
and no other rank-1 matrix does better. For compression scale: a 1000×500
matrix has 500,000 entries, but a rank-10 approximation stores
10 · (1000 + 500 + 1) = 15,010 numbers, about 33 times fewer.

```csharp
// Rank-k approximation from SVD factors: sum of top-k rank-1 terms.
// u[i] is the i-th left singular vector (length m),
// v[i] is the i-th right singular vector (length n).
static double[,] RankKApprox(double[][] u, double[] sigma,
                             double[][] v, int k)
{
    int m = u[0].Length, n = v[0].Length;
    var a = new double[m, n];
    for (int t = 0; t < k; t++)
        for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
                a[i, j] += sigma[t] * u[t][i] * v[t][j];
    return a;
}
```

## Complexity and Pitfalls

A full SVD costs O(min(mn², m²n)), expensive for large matrices; randomized
algorithms compute just the top k components in roughly O(mnk). Pitfalls:
signs of singular vectors are arbitrary (flipping both uᵢ and vᵢ gives the
same A), so never compare them directly across runs; choosing k is a judgment
call, often by cumulative energy Σσᵢ² or a visible gap in the spectrum; and
for sparse data the factors U and V are dense, so storage savings need k to
be genuinely small. Centering matters too when SVD is used for PCA.

## Key Takeaways

- Every matrix factors as A = U Σ Vᵀ: rotate, stretch by singular values,
  rotate.
- Truncating to the top k terms is the optimal rank-k approximation
  (Eckart-Young); the example's rank-1 error is exactly σ₂ = 1.
- The pseudoinverse V Σ⁺ Uᵀ gives stable least-squares solutions.
- Rank-10 storage for a 1000×500 matrix is 15,010 numbers instead of
  500,000, about 33× compression.
