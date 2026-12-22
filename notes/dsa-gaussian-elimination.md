# Gaussian Elimination: Solving Linear Systems

Gaussian elimination solves a system of linear equations by turning it into a triangular system
that is easy to solve backwards. It is the workhorse behind linear solvers, matrix inverses,
determinants, and rank computations: almost every "Solve(A, b)" call in a numerical library is
elimination with some refinements on top. Pivoting is what makes it reliable in floating point.

## The three row operations

Elimination uses operations that do not change the solution set:

- Swap two equations (rows).
- Multiply an equation by a non-zero constant.
- Add a multiple of one equation to another.

Working column by column, pick a pivot row, then use the third operation to zero out every entry
below the pivot in that column. When all columns are done the coefficient matrix is upper
triangular, and back substitution reads off the unknowns from the last equation upwards. Recording
the multipliers used gives the LU factorisation: many right-hand sides then cost O(n^2) each after
one O(n^3) factorisation.

## Worked example

Solve the system:

```text
 x + 2y + 3z = 14
2x -  y +  z =  3
3x +  y - 2z = -1
```

As an augmented matrix, eliminate x from rows 2 and 3:

```text
R2 <- R2 - 2*R1 :  [ 0  -5  -5 | -25 ]
R3 <- R3 - 3*R1 :  [ 0  -5 -11 | -43 ]
```

Now eliminate y from row 3 using the new row 2:

```text
R3 <- R3 - R2   :  [ 0   0  -6 | -18 ]
```

The triangular system is:

```text
 x + 2y + 3z =  14
    -5y - 5z = -25
          -6z = -18
```

Back substitution: z = -18 / -6 = 3. Then -5y - 15 = -25 gives -5y = -10, so y = 2. Finally x = 14
- 2*2 - 3*3 = 14 - 4 - 9 = 1. Checking in the original equations: 1 + 4 + 9 = 14, 2 - 2 + 3 = 3,
and 3 + 2 - 6 = -1. All three hold, so the solution is (x, y, z) = (1, 2, 3).

## Pivoting: the part that keeps it honest

If a pivot is zero, elimination cannot proceed without swapping rows. Worse, a tiny pivot in
floating point forces huge multipliers, and rounding errors explode. Partial pivoting fixes this:
at each column, swap the row with the largest absolute value in that column into the pivot
position. It costs almost nothing and makes elimination backward stable in practice. A column that
is entirely zero below the diagonal means the matrix is singular — the system has no solution or
infinitely many, and the solver should say so instead of dividing by zero.

## C# sketch

```csharp
static double[] Solve(double[,] a, double[] b)
{
    int n = b.Length;
    var m = (double[,])a.Clone(); var x = (double[])b.Clone();

    for (int col = 0; col < n; col++)
    {
        int pivot = col;
        for (int r = col + 1; r < n; r++)
            if (Math.Abs(m[r, col]) > Math.Abs(m[pivot, col])) pivot = r;
        if (Math.Abs(m[pivot, col]) < 1e-12)
            throw new InvalidOperationException("Singular matrix.");
        for (int c = col; c < n; c++) (m[col, c], m[pivot, c]) = (m[pivot, c], m[col, c]);
        (x[col], x[pivot]) = (x[pivot], x[col]);

        for (int r = col + 1; r < n; r++)
        {
            double factor = m[r, col] / m[col, col];
            for (int c = col; c < n; c++) m[r, c] -= factor * m[col, c];
            x[r] -= factor * x[col];
        }
    }
    for (int r = n - 1; r >= 0; r--)          // back substitution
    {
        double sum = x[r];
        for (int c = r + 1; c < n; c++) sum -= m[r, c] * x[c];
        x[r] = sum / m[r, r];
    }
    return x;
}
```

## Complexity and pitfalls

Elimination on an n x n system costs about n^3/3 multiply-adds: O(n^3) time and O(n^2) memory for
a dense matrix. Common pitfalls: forgetting to apply row swaps to the right-hand side; exact `==
0` pivot tests with floats instead of a tolerance; destroying the caller's matrix (clone it, or
document that you do); and using elimination on huge sparse systems, where iterative methods such
as conjugate gradient are far cheaper. It also gives the determinant: the product of the pivots,
times (-1) for each row swap.

## Key Takeaways

- Elimination zeroes entries below each pivot, then back substitution finishes.
- Row swaps, scaling, and adding multiples of rows preserve the solution set.
- Partial pivoting (largest absolute pivot) is essential for floating point.
- Cost is O(n^3); saving the multipliers gives LU for repeated solves.
