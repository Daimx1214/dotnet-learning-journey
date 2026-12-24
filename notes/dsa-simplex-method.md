# Simplex Method

The simplex method solves linear programs: maximize a linear objective
subject to linear inequality constraints and nonnegativity. The feasible
region is a convex polytope, and a linear objective over a polytope always
attains its optimum at a vertex (corner point), if an optimum exists. Simplex
exploits this by walking from vertex to adjacent vertex, each time moving
along an edge that improves the objective, until no improving edge remains.
Despite an exponential worst case, it is extremely fast in practice and still
runs much of the world's industrial optimization.

## How It Works

Add a slack variable to each <= constraint to turn inequalities into
equations. A vertex corresponds to a basic feasible solution: some variables
(basic) are solved in terms of the rest (nonbasic, set to zero). Each pivot
chooses a nonbasic variable with a positive coefficient in the objective to
enter the basis, then applies the minimum-ratio test to decide which basic
variable leaves first so feasibility is preserved. When every objective
coefficient is nonpositive, the current vertex is optimal; that final
expression also certifies optimality, since increasing any nonbasic variable
from zero can only decrease the objective.

## Worked Example

Maximize z = 3x + 5y subject to x <= 4, 2y <= 12, 3x + 2y <= 18, x, y >= 0.
The vertices are (0,0) z=0, (4,0) z=12, (4,3) z=27, (2,6) z=36, (0,6) z=30.

- Start at the origin, z = 0. y has the larger objective coefficient (5), so
  y enters. Ratios: 12/2 = 6 from the second constraint, 18/2 = 9 from the
  third, so the second slack leaves and y = 6. New vertex (0, 6), z = 30.
- Now x enters. With y = 6, the constraints give x <= 4 and 3x <= 18 - 12 = 6,
  so x <= 2 binds first. New vertex (2, 6), z = 3(2) + 5(6) = 36.
- Optimality check: rewriting z in terms of the nonbasic slacks gives
  z = 36 - 1.5 s2 - s3, so no feasible move can improve it. Optimum z = 36
  at (2, 6), reached in two pivots instead of checking all five vertices.

```csharp
// One simplex pivot on a tableau (rows = constraints, last row = objective).
static void Pivot(double[,] t, int pivotRow, int pivotCol)
{
    int rows = t.GetLength(0), cols = t.GetLength(1);
    double pivot = t[pivotRow, pivotCol];
    for (int j = 0; j < cols; j++) t[pivotRow, j] /= pivot;
    for (int i = 0; i < rows; i++)
    {
        if (i == pivotRow) continue;
        double factor = t[i, pivotCol];
        if (factor == 0) continue;
        for (int j = 0; j < cols; j++) t[i, j] -= factor * t[pivotRow, j];
    }
}
```

## Complexity and Pitfalls

The number of vertices can be exponential in the problem size, and crafted
examples (Klee-Minty cubes) force simplex to visit all of them, yet real
problems typically need only a few pivots per constraint. Degeneracy, where a
basic variable is zero, can cause cycling through vertices with no objective
improvement; Bland's rule or perturbation prevents it. Unbounded problems
show up as an entering column with no positive ratio-test entries, and
infeasible ones need a Phase I artificial-variable start. Interior-point
methods offer polynomial guarantees and win on very large sparse problems,
but simplex's warm-start ability keeps it dominant for re-optimization.

## Key Takeaways

- A linear objective over a polytope is optimized at a vertex; simplex walks
  improving edges between adjacent vertices.
- Each pivot swaps one entering and one leaving variable via the ratio test.
- The example reached z = 36 at (2, 6) in two pivots, certified by
  z = 36 - 1.5 s2 - s3.
- Exponential worst case, but fast in practice; watch degeneracy, cycling,
  unboundedness, and infeasibility.
