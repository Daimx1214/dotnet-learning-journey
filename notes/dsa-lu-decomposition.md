# LU Decomposition

LU decomposition factors a square matrix A into a lower-triangular matrix L
(with ones on the diagonal) times an upper-triangular matrix U, so A = LU. It
is exactly Gaussian elimination, recorded: U is the row-echelon result, and L
stores the multipliers used to eliminate entries below the pivots. Once A is
factored, solving Ax = b for any right-hand side becomes two triangular solves,
which is why libraries factor once and solve many times.

## Solving with the Factorization

To solve Ax = b, first solve Ly = b by forward substitution (top to bottom,
each equation introducing one new unknown), then solve Ux = y by back
substitution (bottom to top). Each triangular solve costs O(n^2), far cheaper
than the O(n^3) factorization. The determinant also falls out for free: it is
the product of U's diagonal entries, times (-1)^(number of row swaps) if
pivoting was used.

In practice, partial pivoting is essential: at each elimination step, swap the
largest-magnitude available pivot into place. This gives PA = LU, where P is a
permutation matrix, and keeps multipliers bounded by 1 in magnitude, which
controls rounding-error growth.

## Worked Example

Let A be the matrix with rows [2, 1, 1], [4, 3, 3], [8, 7, 9]. Eliminating
below the first pivot uses multipliers 2 and 4; eliminating below the second
pivot uses multiplier 3. Recording these gives:

```text
L = [1 0 0]    U = [2 1 1]
    [2 1 0]        [0 1 1]
    [4 3 1]        [0 0 2]
```

Check: row 3 of LU is 4*[2,1,1] + 3*[0,1,1] + 1*[0,0,2] = [8, 7, 9], matching
A. Now solve Ax = b with b = (4, 10, 24). Forward substitution on Ly = b:
y1 = 4; 2*y1 + y2 = 10 gives y2 = 2; 4*y1 + 3*y2 + y3 = 24 gives
16 + 6 + y3 = 24, so y3 = 2. Back substitution on Ux = y: 2*x3 = 2 gives
x3 = 1; x2 + x3 = 2 gives x2 = 1; 2*x1 + x2 + x3 = 4 gives x1 = 1. So
x = (1, 1, 1), and indeed A*(1,1,1) = (4, 10, 24). The determinant is
2 * 1 * 2 = 4.

```csharp
// Solve Ux = y where U is upper triangular (back substitution).
static double[] BackSubstitute(double[,] u, double[] y)
{
    int n = y.Length;
    var x = new double[n];
    for (int i = n - 1; i >= 0; i--)
    {
        double sum = y[i];
        for (int j = i + 1; j < n; j++)
            sum -= u[i, j] * x[j];
        x[i] = sum / u[i, i];
    }
    return x;
}

// With U above and y = (4, 2, 2), returns (1, 1, 1).
```

## Complexity and Pitfalls

Factorization costs about (2/3)n^3 floating-point operations; each extra solve
is O(n^2). Pitfalls: a zero pivot without pivoting breaks the algorithm even
for invertible matrices (a permutation matrix is the extreme case); tiny pivots
amplify rounding error, hence partial pivoting; singular matrices reveal
themselves as a zero on U's diagonal; and for sparse matrices, fill-in during
elimination can explode memory unless the ordering is chosen carefully. Never
form the explicit inverse just to solve a system: it is slower and less stable.

## Key Takeaways

- LU decomposition is Gaussian elimination with the multipliers stored in L.
- Solve Ly = b forward, then Ux = y backward; each solve is O(n^2).
- Example: A with rows [2,1,1], [4,3,3], [8,7,9] factors with U diagonal
  2, 1, 2, determinant 4, and solves b = (4,10,24) with x = (1,1,1).
- Always use partial pivoting (PA = LU) for numerical stability.
