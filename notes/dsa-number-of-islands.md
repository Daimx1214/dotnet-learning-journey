# Number of Islands

Given a grid of `'1'` (land) and `'0'` (water), count the islands —
maximal groups of `'1'`s connected horizontally or vertically
(diagonals do not count). It is the standard first graph problem on
a grid, and the pattern behind flood fill, connected components and
region counting.

## DFS Flood Fill

Start a DFS from every unvisited `'1'`. The DFS marks the whole
connected component as visited (by flipping cells to `'0'`), so
each island is counted exactly once, at the moment its first cell
is found.

```csharp
static int NumIslands(char[][] grid)
{
    int rows = grid.Length, cols = grid[0].Length;
    int islands = 0;

    for (int r = 0; r < rows; r++)
    for (int c = 0; c < cols; c++)
    {
        if (grid[r][c] == '1')
        {
            islands++;
            Flood(grid, r, c, rows, cols);
        }
    }
    return islands;
}

static void Flood(char[][] grid, int r, int c, int rows, int cols)
{
    if (r < 0 || r >= rows || c < 0 || c >= cols || grid[r][c] != '1')
        return;

    grid[r][c] = '0'; // Mark visited in place — no extra set needed.
    Flood(grid, r + 1, c, rows, cols);
    Flood(grid, r - 1, c, rows, cols);
    Flood(grid, r, c + 1, rows, cols);
    Flood(grid, r, c - 1, rows, cols);
}
```

## Worked Example

```
1 1 0 0 0
1 1 0 0 0
0 0 1 0 0
0 0 0 1 1
```

- `(0,0)` is land → island 1; the flood fills `(0,0), (0,1),
  (1,0), (1,1)` and stops at the water.
- `(2,2)` is land → island 2; a single cell.
- `(3,3)` is land → island 3; the flood fills `(3,3), (3,4)`.
- Total: **3 islands**.

## Complexity

Each cell is visited at most once and flipped to `'0'` when visited,
so the time is O(rows × cols) and the extra space is O(1) if the
grid is mutated in place. The recursion depth can reach rows × cols
on a grid of all land — for very large grids, use an explicit stack
or BFS with a queue to avoid a stack overflow.

## Variations on the Same Pattern

- **BFS instead of DFS:** same result, same complexity; a queue
  replaces the recursion. Prefer it for large grids.
- **Union-Find:** union each land cell with its right and bottom
  land neighbours, then count distinct roots among land cells.
  O(rows × cols · α(n)) and it never mutates the grid.
- **Max area of island:** same flood fill, but count the cells in
  each component and keep the maximum instead of counting
  components.
- **Closed islands / surrounded regions:** flood fill from the
  border first — any land reachable from the border is not enclosed.
- **Distinct island shapes:** record the relative coordinates of
  each flood fill and hash the normalized shape.

## Gotchas

- Diagonals do **not** connect islands unless the problem says so —
  check the statement before adding the four diagonal directions.
- Mutating the input grid is the usual trick, but if the caller
  needs the grid afterwards, use a separate `bool[,] visited`
  array instead.
- An empty grid (0 rows) needs a guard before touching
  `grid[0].Length`.

## Key Takeaways

- Flood fill from every unvisited `'1'`; each island is counted
  exactly once, when its first cell is found.
- Marking visited cells in place keeps the extra space at O(1) —
  use a separate visited array when the caller needs the grid.
- Time is O(rows × cols): every cell is visited at most once.
- Diagonals do not connect islands unless the problem says so.
- The same pattern counts components, measures the largest island,
  and — flooded from the border — finds enclosed regions.
