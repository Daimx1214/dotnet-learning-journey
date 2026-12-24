# Principal Component Analysis

Principal Component Analysis (PCA) finds the directions along which data
varies most. The first principal component is the unit vector maximizing the
variance of the data projected onto it; the second is the best direction
perpendicular to the first, and so on. Keeping only the top few components
gives a lower-dimensional summary that retains as much variance as possible,
which is useful for compression, visualization, denoising, and speeding up
downstream models.

## How It Works

First center the data by subtracting the mean of each feature (and usually
standardize features to unit variance if their units differ). Then compute
the covariance matrix Σ = (1/n) XᵀX of the centered data. The principal
components are the eigenvectors of Σ, and each eigenvalue λᵢ is the variance
along that component, so λᵢ / Σλ is the fraction of total variance explained.
In practice PCA is computed via the singular value decomposition of X, which
is numerically stabler than forming Σ explicitly. Projecting a centered point
onto the top k eigenvectors gives its k-dimensional representation; multiplying
back reconstructs an approximation whose error is exactly the discarded
variance.

## Worked Example

Take four points: (3, 1), (1, -1), (-1, 1), (-3, -1). Their mean is (0, 0),
so they are already centered. The covariance matrix (dividing by n = 4) is
[[5, 1], [1, 1]]: Var(x) = (9+1+1+9)/4 = 5, Var(y) = (1+1+1+1)/4 = 1, and
Cov(x, y) = (3-1-1+3)/4 = 1. The eigenvalues solve λ² - 6λ + 4 = 0, giving
λ₁ = 3 + √5 ≈ 5.236 and λ₂ = 3 - √5 ≈ 0.764. Total variance is 6, so PC1
explains 5.236/6 ≈ 87.3% of it and PC2 the remaining 12.7%. The first
eigenvector satisfies y = (λ₁ - 5)x ≈ 0.236x, normalized to about
(0.973, 0.230): mostly the x-axis, tilted slightly upward because x and y
covary positively. Projecting the points onto PC1 gives coordinates about
3.150, 0.744, -0.744, -3.150, so a 1D summary keeps most of the spread.

```csharp
// Project centered points onto the top-k components (rows of components).
static double[][] Project(double[][] centered, double[][] components)
{
    int k = components.Length;
    return centered.Select(x =>
    {
        var coords = new double[k];
        for (int c = 0; c < k; c++)
            for (int j = 0; j < x.Length; j++)
                coords[c] += x[j] * components[c][j];
        return coords;
    }).ToArray();
}

// Fraction of variance explained by each eigenvalue.
static double[] VarianceExplained(double[] eigenvalues)
{
    double total = eigenvalues.Sum();
    return eigenvalues.Select(l => l / total).ToArray();
}
```

## Complexity and Pitfalls

Forming the covariance matrix costs O(n·d²) and eigendecomposition O(d³),
which is fine for moderate d; randomized SVD handles large data by computing
only the top components. Pitfalls: PCA is sensitive to feature scale, so a
feature measured in millimetres will dominate one in kilometres unless
standardized; it only finds linear structure, so curved manifolds need other
methods; and components are directions of variance, not necessarily of
predictive usefulness — a low-variance feature can still be the one that
matters for a label. Outliers also drag the components toward themselves.

## Key Takeaways

- PCA directions are the eigenvectors of the covariance matrix; eigenvalues
  are the variances along them.
- In the example, λ₁ ≈ 5.236 of total variance 6 means PC1 alone explains
  about 87.3%.
- Always center, and standardize when feature units differ.
- Variance retained is not the same as information relevant to a task.
