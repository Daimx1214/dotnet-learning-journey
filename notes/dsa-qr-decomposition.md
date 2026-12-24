# QR Decomposition

QR decomposition factors a matrix A into A = QR, where Q has orthonormal
columns and R is upper triangular. It is the standard tool for solving
least-squares problems and a building block of eigenvalue algorithms. The
idea is Gram-Schmidt orthogonalization: process the columns of A one at a
time, subtract from each column its projections onto the orthonormal
directions found so far, and normalize what remains. The projection
coefficients and norms fill in R, so A = QR holds exactly by construction.

## How It Works

For columns a₁, a₂, ...: set r₁₁ = ||a₁|| and q₁ = a₁/r₁₁. For each later
column aⱼ, compute rᵢⱼ = qᵢ·aⱼ for i < j, subtract Σ rᵢⱼqᵢ from aⱼ, then
normalize the remainder to get qⱼ with rⱼⱼ as its norm. In floating point,
classical Gram-Schmidt loses orthogonality when columns are nearly parallel;
modified Gram-Schmidt (subtracting projections one at a time) is better, and
Householder reflections — applying orthogonal reflector matrices that zero
out one column at a time — are the most stable and what libraries use. For
least squares min ||Ax - b||, substituting A = QR turns the problem into
Rx = Qᵀb, since orthogonal Q preserves lengths; R is triangular, so x falls
out by back substitution, no normal equations and no squaring of the
condition number.

## Worked Example

Let A have columns a₁ = (1, 1, 0) and a₂ = (1, 0, 1). First,
r₁₁ = ||a₁|| = √2 ≈ 1.414 and q₁ = (0.707, 0.707, 0). Next,
r₁₂ = q₁·a₂ = 0.707. Subtracting the projection:
u₂ = a₂ - 0.707·q₁ = (1, 0, 1) - (0.5, 0.5, 0) = (0.5, -0.5, 1).
Its norm is r₂₂ = √(0.25 + 0.25 + 1) = √1.5 ≈ 1.225, so
q₂ = (0.408, -0.408, 0.816). Thus R = [[1.414, 0.707], [0, 1.225]].
Now solve least squares for b = (1, 1, 1): Qᵀb = (q₁·b, q₂·b)
= (1.414, 0.816). Back substitution: x₂ = 0.816/1.225 = 0.667, then
x₁ = (1.414 - 0.707·0.667)/1.414 = 0.667. So x = (2/3, 2/3), giving
Ax = (4/3, 2/3, 2/3) and residual b - Ax = (-1/3, 1/3, 1/3), which is
perpendicular to both columns of A, as least squares requires.

```csharp
// Modified Gram-Schmidt QR for a tall matrix given by columns.
// Returns (Q columns, R as jagged rows).
static (double[][] Q, double[][] R) Qr(double[][] cols)
{
    int n = cols.Length, m = cols[0].Length;
    var q = new double[n][];
    var r = new double[n][];
    var work = cols.Select(c => (double[])c.Clone()).ToArray();
    for (int j = 0; j < n; j++)
    {
        r[j] = new double[n];
        r[j][j] = Math.Sqrt(work[j].Sum(v => v * v));
        q[j] = work[j].Select(v => v / r[j][j]).ToArray();
        for (int k = j + 1; k < n; k++)   // remove q[j] from later columns
        {
            double proj = q[j].Zip(work[k], (a, b) => a * b).Sum();
            r[j][k] = proj;
            for (int i = 0; i < m; i++) work[k][i] -= proj * q[j][i];
        }
    }
    return (q, r);
}
```

## Complexity and Pitfalls

QR of an m×n matrix costs O(mn²) operations, about twice the normal equations
but far more accurate. Pitfalls: if a column is (nearly) a combination of
previous ones, rⱼⱼ comes out near zero and dividing by it explodes — column
pivoting, which processes the largest remaining column first, detects rank
deficiency; classical Gram-Schmidt in floating point can produce Q columns
that are not orthogonal to working precision, so prefer modified
Gram-Schmidt or Householder; and signs of Q's columns are a convention
(usually rⱼⱼ > 0), so results may differ from another library by sign flips.

## Key Takeaways

- QR orthogonalizes A's columns (Gram-Schmidt or Householder) and records
  the coefficients in upper-triangular R.
- Least squares min ||Ax - b|| becomes Rx = Qᵀb, solved by back
  substitution without forming AᵀA.
- In the example, x = (2/3, 2/3) with residual (-1/3, 1/3, 1/3)
  perpendicular to A's columns.
- Use Householder or modified Gram-Schmidt for stability, and pivoting to
  expose rank deficiency.
