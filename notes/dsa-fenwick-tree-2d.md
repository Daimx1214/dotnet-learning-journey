# 2D Fenwick Tree (DSA)

A 1D Fenwick tree (BIT) answers prefix sums with point updates in O(log n). A 2D Fenwick tree does the same for a matrix: add a value to one cell, or ask for the sum of any rectangle, both in O(log² n). The trick is the same lowbit idea, applied in both dimensions — the tree is a grid of partial sums, and a prefix sum decomposes into O(log² n) stored rectangles.

## The 2D Prefix Formula

The tree stores, at each cell `(i, j)`, the sum of a rectangle of the original grid ending at `(i, j)`, with side lengths `lowbit(i)` and `lowbit(j)`. A 2D prefix sum `PrefixSum(x, y)` — the sum of rows 1..x and columns 1..y — walks `i` down by its lowbit and `j` down by its lowbit, collecting the stored rectangles. A rectangle sum then follows from four prefix sums, by inclusion–exclusion:

```text
RectSum(x1, y1, x2, y2) = P(x2, y2) − P(x1−1, y2) − P(x2, y1−1) + P(x1−1, y1−1)
```

```csharp
public sealed class FenwickTree2D
{
    private readonly long[,] _tree;
    private readonly int _rows, _cols;

    public FenwickTree2D(int rows, int cols)
    {
        _rows = rows; _cols = cols;
        _tree = new long[rows + 1, cols + 1]; // 1-indexed; row 0 / column 0 unused.
    }

    // Add 'delta' to the cell at 1-based (row, col).
    public void Add(int row, int col, long delta)
    {
        for (int i = row; i <= _rows; i += i & -i)
            for (int j = col; j <= _cols; j += j & -j)
                _tree[i, j] += delta;
    }

    // Sum of rows 1..row and columns 1..col.
    public long PrefixSum(int row, int col)
    {
        long sum = 0;
        for (int i = row; i > 0; i -= i & -i)
            for (int j = col; j > 0; j -= j & -j)
                sum += _tree[i, j];
        return sum;
    }

    // Sum of the rectangle (row1, col1) .. (row2, col2), inclusive, 1-based.
    public long RectangleSum(int row1, int col1, int row2, int col2)
        => PrefixSum(row2, col2)
         - PrefixSum(row1 - 1, col2)
         - PrefixSum(row2, col1 - 1)
         + PrefixSum(row1 - 1, col1 - 1);
}
```

`Add` climbs in both dimensions (adding the lowbit), touching O(log² n) cells; `PrefixSum` descends in both dimensions (subtracting the lowbit), collecting O(log² n) stored rectangles. Both loops nest, which is where the squared logarithm comes from. Everything is 1-indexed, exactly as in the 1D case — index 0 is unused so the bit arithmetic works.

## Worked Example: A 4 × 4 Grid

Fill the grid with the numbers 1 to 16 in row-major order:

```text
row 1:  1   2   3   4
row 2:  5   6   7   8
row 3:  9  10  11  12
row 4: 13  14  15  16
```

Prefix sums, checked by adding the cells directly:

```text
PrefixSum(3, 3) = (1+2+3) + (5+6+7) + (9+10+11) = 6 + 18 + 30 = 54
PrefixSum(4, 4) = 1 + 2 + ... + 16 = 136
```

Rectangle sums via the inclusion–exclusion formula. First the prefix sums needed: `P(3,4)` is rows 1–3, all columns: row 1 = 10, row 2 = 26, row 3 = 42, total 78. `P(1,4)` = 10, `P(3,1)` = 1 + 5 + 9 = 15, `P(1,1)` = 1. So:

```text
RectangleSum(2, 2, 3, 4) = P(3,4) − P(1,4) − P(3,1) + P(1,1)
                          = 78 − 10 − 15 + 1 = 54
```

Adding the cells directly confirms it: (6+7+8) + (10+11+12) = 21 + 33 = 54. Similarly `RectangleSum(2,2,3,3)` = (6+7) + (10+11) = 34. (All four numbers — 54, 136, 54, 34 — were recomputed independently with Python before being written here.)

Now update: `Add(2, 3, 5)` changes the cell at row 2, column 3 from 7 to 12. After the update, `PrefixSum(3, 3)` becomes 54 + 5 = 59, and reading the single cell back as `RectangleSum(2, 3, 2, 3)` gives 12 — both confirmed by direct addition.

## Inside the Tree: What the Cells Store

After building the tree over the 1–16 grid, the internal `_tree` array holds these values (rows 1–4, columns 1–4):

```text
tree row 1: [ 1,  3,  3, 10]
tree row 2: [ 6, 14, 10, 36]
tree row 3: [ 9, 19, 11, 42]
tree row 4: [28, 60, 36, 136]
```

Each cell covers a rectangle ending at itself with side lengths given by the lowbits: `tree[2][2] = 14` covers rows 1–2 and columns 1–2 (1 + 2 + 5 + 6 = 14); `tree[4][2] = 60` covers all four rows and columns 1–2 (1 + 2 + 5 + 6 + 9 + 10 + 13 + 14 = 60); `tree[1][4] = 10` is just the first row (1 + 2 + 3 + 4); and `tree[4][4] = 136` is the whole grid. Now trace `PrefixSum(3, 3)`: the loops collect `tree[3][3] = 11` (cell (3,3) alone, lowbit 1), `tree[3][2] = 19` (row 3, columns 1–2: 9 + 10), `tree[2][3] = 10` (rows 1–2, column 3: 3 + 7), and `tree[2][2] = 14` (rows 1–2, columns 1–2) — 11 + 19 + 10 + 14 = 54, matching the direct sum. (The internal array and the trace were produced by simulating the build in Python before being written here.)

## Range Updates and Other Operations

The structure above does point updates and rectangle queries. The other combinations follow the 1D playbook, extended to two dimensions: a *rectangle add, point query* is a single 2D BIT with the four-corner difference trick (`Add(x1,y1,+v)`, `Add(x1,y2+1,−v)`, `Add(x2+1,y1,−v)`, `Add(x2+1,y2+1,+v)`), and a *rectangle add, rectangle sum* needs four 2D BITs (the 2D analogue of the two-tree 1D trick) — correct but fiddly, and usually a sign that a 2D segment tree with lazy propagation is the cleaner tool. Like the 1D BIT, the 2D BIT only supports invertible operations (sum, product, XOR); range minimum/maximum needs a 2D segment tree or a sparse table.

## Building the Tree in O(n · m)

Adding each cell with `Add` costs O(log² n), so building from a full grid that way costs O(n·m·log² n). A faster build fills the tree directly in O(n·m): initialise `tree[i][j]` with the grid value, then propagate each cell to its lowbit successors (the same cells `Add` would touch), in increasing index order so every propagation lands on a cell that has already accumulated its own value. The 1D version is the classic linear-time BIT build; the 2D version is the same idea in both dimensions. For a one-off build from a known grid, the direct build is worth it; for incremental construction, plain `Add` calls are simpler and the log² factor rarely matters.

## 2D BIT vs 2D Segment Tree vs Prefix Sums

If the grid never changes, plain 2D prefix sums answer any rectangle in O(1) after O(n·m) preprocessing — no tree needed. The 2D BIT earns its place when the grid changes: point updates and rectangle queries in O(log² n) with a tiny implementation (about thirty lines) and O(n·m) memory. A 2D segment tree is more general (range min/max, range updates with lazy propagation) but costs four times the memory and considerably more code. For a grid up to a few thousand on a side with frequent updates, the 2D BIT is the pragmatic default; for static data, prefix sums win outright.

## Key Takeaways

- A 2D Fenwick tree stores partial rectangle sums indexed by the lowbit in both dimensions; point update and prefix sum both cost O(log² n).
- A rectangle sum is four prefix sums by inclusion–exclusion: `P(x2,y2) − P(x1−1,y2) − P(x2,y1−1) + P(x1−1,y1−1)`.
- Verified by hand (and recomputed in Python) on the 1–16 grid: `PrefixSum(3,3) = 54`, `PrefixSum(4,4) = 136`, `RectangleSum(2,2,3,4) = 54`, `RectangleSum(2,2,3,3) = 34`; after `Add(2,3,5)`, `PrefixSum(3,3) = 59`.
- Rectangle-add / point-query works with the four-corner difference trick on one tree; rectangle-add / rectangle-sum needs four trees.
- Like the 1D BIT, it only supports invertible operations — range min/max needs a 2D segment tree.
- If the grid never changes, plain 2D prefix sums answer rectangles in O(1); the 2D BIT is for grids that change.
