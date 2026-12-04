# Dancing Links (DLX)

## The Problem

An exact cover problem: given a universe of items and a collection of sets, choose a subcollection that covers every item exactly once. Sudoku, N-Queens, polyomino tiling and pentomino puzzles are all exact cover problems. Algorithm X is the classic backtracking search for them, and Dancing Links (DLX) is Donald Knuth's efficient implementation of it.

The sets are stored as a sparse binary matrix with doubly linked lists in both directions (up/down per column, left/right per row), plus a header row of column objects. Covering a column removes it and every row that contains a 1 in it; uncovering restores everything exactly, because the links were never destroyed, only bypassed. That is the "dancing": nodes unlink and relink in `O(1)` per removal, so backtracking is almost free.

## Worked Example

Universe `{1, 2, 3, 4}` and sets:

| Set | Elements |
|-----|----------|
| A | {1, 2} |
| B | {3, 4} |
| C | {1, 3} |
| D | {2, 4} |

Enumerate all exact covers by hand. Pick A first: it covers 1 and 2, leaving `{3, 4}`, which only B covers, so `{A, B}` is a solution. Pick C first: it covers 1 and 3, leaving `{2, 4}`, which only D covers, so `{C, D}` is a solution. Pick B first: leaves `{1, 2}`, covered only by A, the same `{A, B}` solution. Pick D first: leaves `{1, 3}`, covered only by C, the same `{C, D}` solution. There are exactly **2** solutions.

Algorithm X on this example: choose the column with the fewest rows (the minimum-remaining-values heuristic). All columns have 2 rows, so pick column 1 (rows A and C). Try A: cover column 1 and column 2, and remove rows A, C (column 1) and A, D (column 2). Columns 3 and 4 remain with only row B, so B is forced and the solution `{A, B}` is found. Backtrack, try C: symmetric, forcing D, giving `{C, D}`.

## Sudoku and N-Queens as Exact Cover

For 9x9 Sudoku there are 324 constraints (81 cell-filled, 81 row-digit, 81 column-digit, 81 box-digit) and 729 candidate rows (9 rows x 9 columns x 9 digits). Choosing a row (placing a digit) covers 4 constraints at once. DLX solves typical newspaper Sudokus in well under a millisecond.

For N-Queens, the constraints are the `n` rows, `n` columns and `2n - 1` diagonals in each direction. Note that diagonals are not exact-cover constraints in the strict sense (a diagonal may stay empty), so they are modelled as secondary columns that DLX covers at most once rather than exactly once. The 4-Queens problem has exactly **2** solutions, the mirror pair:

```text
.Q..    ..Q.
...Q    Q...
Q...    ...Q
..Q.    .Q..
```

## Implementation Sketch

```csharp
// DLX node: doubly linked in both directions.
sealed class DlxNode
{
    public DlxNode L, R, U, D;   // left, right, up, down
    public DlxColumn C;          // owning column header
    public int RowId;            // which set this node belongs to
}

sealed class DlxColumn : DlxNode
{
    public int Size;             // number of rows in this column
    public string Name = "";
}

static void Cover(DlxColumn c)
{
    c.R.L = c.L; c.L.R = c.R;                 // unlink column header
    for (var i = c.D; i != c; i = i.D)
        for (var j = i.R; j != i; j = j.R)
        {
            j.D.U = j.U; j.U.D = j.D;         // unlink row node
            j.C.Size--;
        }
}

static void Uncover(DlxColumn c)
{
    for (var i = c.U; i != c; i = i.U)
        for (var j = i.L; j != i; j = j.L)
        {
            j.C.Size++;
            j.D.U = j; j.U.D = j;             // relink row node
        }
    c.R.L = c; c.L.R = c;                     // relink column header
}
```

The search itself picks the column with the smallest `Size`, tries each row in it (cover, recurse, uncover), and records a solution when no columns remain. Uncovering must iterate in the exact reverse order of covering, which the code above does.

## Complexity

| Aspect | Bound |
|--------|-------|
| Cover / uncover of one column | `O(number of 1s removed)` |
| Search | exponential in the worst case (exact cover is NP-complete) |
| Practical Sudoku | sub-millisecond for typical puzzles |

DLX does not change the worst-case complexity; it makes the constant factor tiny by turning every cover/uncover into pointer surgery instead of copying matrices.

## Key Takeaways

- Exact cover means choosing sets that cover every item exactly once; Sudoku, N-Queens and tiling puzzles all reduce to it.
- Dancing Links stores the matrix as circular doubly linked lists, so covering and uncovering a column is `O(1)` pointer work per node and backtracking restores the exact previous state.
- The worked example has exactly 2 solutions, `{A, B}` and `{C, D}`, found by trying each row of the smallest column.
- Always pick the column with the fewest remaining rows (minimum-remaining-values); it prunes the search dramatically.
- Diagonals in N-Queens are secondary columns (covered at most once), not primary exact-cover constraints.
