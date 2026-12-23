# Cholesky Decomposition

Cholesky decomposition factors a symmetric positive-definite matrix A as
A = L L^T, where L is lower triangular with positive diagonal entries. It is
the symmetric counterpart of LU decomposition, and because it exploits symmetry
it needs about half the work and half the storage. Positive-definite matrices
arise constantly in practice: covariance matrices, Gram matrices X^T X in least
squares, and Hessians near a minimum are all symmetric positive definite (or
semi-definite).

## The Algorithm

Entries of L are computed row by row. The diagonal entry is
L_ii = sqrt(A_ii - sum over k<i of L_ik^2), and off-diagonal entries below it
are L_ji = (A_ji - sum over k<i of L_jk L_ik) / L_ii for j > i. Only the lower
triangle of A is read. If a quantity under a square root goes negative, the
matrix is not positive definite and the algorithm stops, which makes Cholesky
a practical test for positive definiteness. Solving Ax = b then takes two
triangular solves: Ly = b forward, then L^T x = y backward, exactly as with LU
but with L^T in place of U.

## Worked Example

Let A have rows [4, 2, 2], [2, 5, 3], [2, 3, 6]. Computing L:

```text
L11 = sqrt(4) = 2
L21 = 2 / 2 = 1          L22 = sqrt(5 - 1) = 2
L31 = 2 / 2 = 1          L32 = (3 - 1*1) / 2 = 1
                         L33 = sqrt(6 - 1 - 1) = 2
```

So L has rows [2, 0, 0], [1, 2, 0], [1, 1, 2]. Verify the (3,2) entry of
L L^T: row 3 dot row 2 = 1*1 + 1*2 + 2*0 = 3, matching A. The determinant of A
is the square of the product of L's diagonal: (2*2*2)^2 = 64.

Solve Ax = b with b = (8, 10, 11). Forward substitution on Ly = b: 2*y1 = 8
gives y1 = 4; y1 + 2*y2 = 10 gives y2 = 3; y1 + y2 + 2*y3 = 11 gives y3 = 2.
Back substitution on L^T x = y: 2*x3 = 2 gives x3 = 1; 2*x2 + x3 = 3 gives
x2 = 1; 2*x1 + x2 + x3 = 4 gives x1 = 1. So x = (1, 1, 1), and indeed
A*(1,1,1) = (8, 10, 11).

```csharp
// Cholesky factor L of a symmetric positive-definite matrix a.
static double[,] Cholesky(double[,] a)
{
    int n = a.GetLength(0);
    var l = new double[n, n];
    for (int i = 0; i < n; i++)
    {
        for (int j = 0; j <= i; j++)
        {
            double sum = a[i, j];
            for (int k = 0; k < j; k++)
                sum -= l[i, k] * l[j, k];
            if (i == j)
            {
                if (sum <= 0)
                    throw new ArgumentException("Matrix is not positive definite.");
                l[i, i] = Math.Sqrt(sum);
            }
            else
            {
                l[i, j] = sum / l[j, j];
            }
        }
    }
    return l;
}

// Cholesky of the example matrix returns rows [2,0,0], [1,2,0], [1,1,2].
```

## Complexity and Pitfalls

Factorization costs about n^3/3 operations, half of LU, and no pivoting is
needed for stability when A is genuinely positive definite. Pitfalls: feeding
in a matrix that is only positive semi-definite, such as a covariance matrix
from collinear data, makes a diagonal term hit zero or go slightly negative
from rounding; common fixes are adding a small jitter to the diagonal or using
a pivoted Cholesky / LDL^T variant. Also remember the input must actually be
symmetric: the algorithm reads one triangle and silently ignores the other, so
an asymmetric input produces a confidently wrong answer.

## Key Takeaways

- For symmetric positive-definite A, A = L L^T with L lower triangular.
- Example: A with rows [4,2,2], [2,5,3], [2,3,6] gives L rows [2,0,0],
  [1,2,0], [1,1,2], determinant 64, and solves b = (8,10,11) with x = (1,1,1).
- About n^3/3 work, half of LU, and failure signals non-positive-definiteness.
- Watch for semi-definite inputs and asymmetric data.
