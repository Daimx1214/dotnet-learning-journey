// Number of islands demo: count connected groups of '1's in a grid
// (horizontal/vertical adjacency only) with a DFS flood fill.
//
// Start a flood fill from every unvisited '1'. The fill marks the
// whole component as visited, so each island is counted exactly once,
// at the moment its first cell is found.
//
// Worked grids (hand-checked):
//   grid 1 -> 3 islands: top-left 2x2 block, lone (2,2), bottom-right pair
//   grid 2 -> 0 islands: all water
//   grid 3 -> 1 island:  a single cell
//   grid 4 -> 5 islands: checkerboard, diagonals do not connect
//
// Run with: dotnet run   (single file, top-level statements, .NET 8)

char[][] grid1 =
{
    new[] { '1', '1', '0', '0', '0' },
    new[] { '1', '1', '0', '0', '0' },
    new[] { '0', '0', '1', '0', '0' },
    new[] { '0', '0', '0', '1', '1' },
};

char[][] grid2 =
{
    new[] { '0', '0', '0' },
    new[] { '0', '0', '0' },
};

char[][] grid3 = { new[] { '1' } };

char[][] grid4 =
{
    new[] { '1', '0', '1' },
    new[] { '0', '1', '0' },
    new[] { '1', '0', '1' },
};

Console.WriteLine("=== Number of islands (DFS flood fill) ===");
Console.WriteLine();

foreach (var (grid, expected, label) in new[]
         {
             (grid1, 3, "grid 1 (2x2 block + lone cell + pair)"),
             (grid2, 0, "grid 2 (all water)"),
             (grid3, 1, "grid 3 (single cell)"),
             (grid4, 5, "grid 4 (checkerboard)"),
         })
{
    // NumIslands mutates the grid, so work on a copy.
    char[][] copy = grid.Select(row => (char[])row.Clone()).ToArray();
    int actual = NumIslands(copy);
    string verdict = actual == expected ? "MATCH" : "MISMATCH";
    Console.WriteLine($"{label}: islands = {actual} (expected {expected})  -> {verdict}");
}

Console.WriteLine();
Console.WriteLine("Hand-checks: grid 1 has 3 islands, grid 4 has 5 (diagonals do not connect).");

// --- Flood fill ------------------------------------------------------------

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
