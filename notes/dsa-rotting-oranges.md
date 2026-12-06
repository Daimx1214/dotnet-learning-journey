# Rotting Oranges — Multi-Source BFS

A grid holds fresh oranges (`1`), rotten oranges (`2`) and empty
cells (`0`). Every minute, each rotten orange rots its four
neighbours. The task: how many minutes until every orange is rotten,
or `-1` if some fresh orange can never rot.

This is the canonical **multi-source BFS** problem: instead of one
starting node, the queue starts with *all* rotten oranges at once,
so the BFS level is exactly the minute count.

```csharp
static int OrangesRotting(int[][] grid)
{
    int rows = grid.Length, cols = grid[0].Length;
    var queue = new Queue<(int r, int c)>();
    int fresh = 0;

    for (int r = 0; r < rows; r++)
    for (int c = 0; c < cols; c++)
    {
        if (grid[r][c] == 2) queue.Enqueue((r, c));
        else if (grid[r][c] == 1) fresh++;
    }

    if (fresh == 0) return 0; // Nothing to rot.

    int minutes = 0;
    int[] dr = { 1, -1, 0, 0 };
    int[] dc = { 0, 0, 1, -1 };

    while (queue.Count > 0)
    {
        int levelSize = queue.Count;
        bool rottedAny = false;

        for (int i = 0; i < levelSize; i++)
        {
            var (r, c) = queue.Dequeue();
            for (int d = 0; d < 4; d++)
            {
                int nr = r + dr[d], nc = c + dc[d];
                if (nr < 0 || nr >= rows || nc < 0 || nc >= cols) continue;
                if (grid[nr][nc] != 1) continue;

                grid[nr][nc] = 2; // Rot it now, so it is not enqueued twice.
                fresh--;
                queue.Enqueue((nr, nc));
                rottedAny = true;
            }
        }

        if (rottedAny) minutes++;
    }

    return fresh == 0 ? minutes : -1;
}
```

## Worked Example

```
2 1 1
1 1 0
0 1 1
```

- Minute 0: rotten at `(0,0)`; 6 fresh oranges.
- Minute 1: `(0,1)` and `(1,0)` rot. 4 fresh left.
- Minute 2: `(0,2)` and `(1,1)` rot. 2 fresh left.
- Minute 3: `(2,1)` rots. 1 fresh left.
- Minute 4: `(2,2)` rots. 0 fresh left.
- Answer: **4 minutes**.

A second grid shows the `-1` case:

```
2 1 1
0 1 1
1 0 1
```

The fresh orange at `(2,0)` is walled off by empty cells — no rotten
orange can ever reach it, so the answer is `-1` even though the
other oranges all rot.

## Why Multi-Source BFS Works

BFS from a single source computes the shortest distance to every
reachable cell. Starting the queue with *all* sources at distance 0
computes, for each cell, the distance to the *nearest* source — which
is exactly the minute that cell rots. The level-by-level loop is the
clock: one level is one minute, and the loop only increments the
clock when something actually rotted, so a trailing empty level
never inflates the answer.

## Complexity

Each cell is enqueued at most once and examined a constant number of
times: O(rows × cols) time, O(rows × cols) space for the queue in
the worst case (a grid full of rotten oranges). The in-place
mutation of the grid doubles as the visited set.

## The Pattern Elsewhere

Multi-source BFS shows up whenever many things spread at the same
speed:

- **Walls and gates / 0-1 BFS variants:** distance to the nearest
  gate, nearest hospital, nearest exit.
- **Rotting oranges** is the same problem as "minimum time for a
  signal to reach every node from several starting nodes".
- **Pacific-Atlantic water flow:** start BFS from both oceans'
  borders instead of from one cell.
- **01 Matrix:** distance of each cell to the nearest zero — the
  same multi-source BFS with `0` cells as sources.

## Gotchas

- Count `fresh` up front: if it is 0, the answer is 0 without any
  BFS, even when there are no rotten oranges at all.
- Increment the minute only when at least one orange rotted in the
  level; otherwise a final empty level adds a phantom minute.
- Mark a cell rotten the moment it is enqueued, not when it is
  dequeued — otherwise the same cell can be enqueued several times
  from different neighbours.

## Key Takeaways

- Multi-source BFS starts the queue with every rotten orange, so
  the BFS level is exactly the minute a cell rots.
- Count fresh oranges up front — if there are none, the answer is 0
  without any BFS.
- Increment the minute only when at least one orange rotted in the
  level, or a trailing empty level adds a phantom minute.
- Mark a cell rotten when it is enqueued, not when it is dequeued,
  so it is never enqueued twice.
- Any fresh orange left when the queue empties means the answer is
  `-1`.
