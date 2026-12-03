# The Hungarian Algorithm

## The Assignment Problem

The assignment problem: `n` workers and `n` jobs, with a cost `C[i][j]` for assigning worker `i` to job `j`. Find a one-to-one assignment (a permutation) that minimises the total cost. A brute-force check of all `n!` permutations is hopeless beyond tiny `n` (for `n = 10` that is 3,628,800 permutations). The Hungarian algorithm, also called the Kuhn-Munkres algorithm, solves it in `O(n^3)` time.

The idea is to maintain dual variables (potentials) `u[i]` for workers and `v[j]` for jobs such that `u[i] + v[j] <= C[i][j]` for every pair, and to build a matching using only edges where equality holds (`u[i] + v[j] = C[i][j]`). When a perfect matching exists on equality edges, its cost equals the sum of the potentials, which proves it is optimal: no other assignment can cost less than the sum of the potentials, because every assignment's cost is at least that sum. If no perfect matching exists on equality edges, the potentials are adjusted to create new equality edges, and the process repeats. Each augmentation adds one worker to the matching, so `n` augmentations give the optimum.

## Worked Example: A 3x3 Cost Matrix

Costs (rows = workers A, B, C; columns = jobs 1, 2, 3):

|       | Job 1 | Job 2 | Job 3 |
|-------|-------|-------|-------|
| **A** | 9     | 2     | 7     |
| **B** | 6     | 4     | 3     |
| **C** | 5     | 8     | 1     |

First, verify the optimum by enumerating all 6 permutations by hand:

| Assignment | Cost | Total |
|------------|------|-------|
| A-1, B-2, C-3 | 9 + 4 + 1 | 14 |
| A-1, B-3, C-2 | 9 + 3 + 8 | 20 |
| A-2, B-1, C-3 | 2 + 6 + 1 | **9** |
| A-2, B-3, C-1 | 2 + 3 + 5 | 10 |
| A-3, B-1, C-2 | 7 + 6 + 8 | 21 |
| A-3, B-2, C-1 | 7 + 4 + 5 | 16 |

The minimum is **9**, achieved by A-2, B-1, C-3.

Now follow the Hungarian steps to see how the algorithm finds it without enumerating permutations. Step 1, subtract each row's minimum from the row:

```text
Row minima: A -> 2, B -> 3, C -> 1

After row reduction:
A:  7  0  5
B:  3  1  0
C:  4  7  0
```

Step 2, subtract each column's minimum from the column (column minima are 3, 0, 0):

```text
After column reduction:
A:  4  0  5
B:  0  1  0
C:  1  7  0
```

Step 3, cover all zeros with the fewest lines. Zeros are at A-2, B-1, B-3, C-3. Three lines suffice (column 3, row B, column 2 covers A-2 and B-3... check: lines = column 3 covers B-3 and C-3, row B covers B-1, column 2 covers A-2; that is 3 lines = n), so an optimal assignment exists among the zeros: A-2, B-1, C-3. Reading the original costs: 2 + 6 + 1 = **9**, matching the brute-force minimum.

## Implementation Sketch

The `O(n^3)` version works with potentials and a single augmenting-path search per worker, using arrays rather than a matrix of zeros. The classic formulation minimises cost; for maximisation, negate the costs or subtract them from a large constant first. Rectangular matrices (more workers than jobs, or vice versa) are padded with dummy rows or columns of zero cost.

```csharp
// O(n^3) Hungarian algorithm for minimisation, 1-based arrays.
// cost[i][j] is the cost of assigning worker i to job j.
static int[] Hungarian(int[,] cost, int n)
{
    var u = new int[n + 1];
    var v = new int[n + 1];
    var p = new int[n + 1];   // p[j] = worker matched to job j
    var way = new int[n + 1];

    for (int i = 1; i <= n; i++)
    {
        p[0] = i;
        int j0 = 0;
        var minv = new int[n + 1];
        var used = new bool[n + 1];
        Array.Fill(minv, int.MaxValue);

        do
        {
            used[j0] = true;
            int i0 = p[j0], delta = int.MaxValue, j1 = 0;
            for (int j = 1; j <= n; j++)
            {
                if (used[j]) continue;
                int cur = cost[i0, j] - u[i0] - v[j];
                if (cur < minv[j]) { minv[j] = cur; way[j] = j0; }
                if (minv[j] < delta) { delta = minv[j]; j1 = j; }
            }
            for (int j = 0; j <= n; j++)
            {
                if (used[j]) { u[p[j]] += delta; v[j] -= delta; }
                else minv[j] -= delta;
            }
            j0 = j1;
        } while (p[j0] != 0);

        // Augment the matching along the recorded path.
        do
        {
            int j1 = way[j0];
            p[j0] = p[j1];
            j0 = j1;
        } while (j0 != 0);
    }

    // p[j] is the worker assigned to job j; invert to worker -> job.
    var assignment = new int[n + 1];
    for (int j = 1; j <= n; j++) assignment[p[j]] = j;
    return assignment;
}
```

## Complexity

| Aspect | Bound |
|--------|-------|
| Time | `O(n^3)` |
| Space | `O(n^2)` for the cost matrix, `O(n)` auxiliary |
| Brute force comparison | `O(n!)` |

Each of the `n` workers triggers one augmenting-path search that scans `O(n)` jobs per step and runs for at most `n` steps, giving `O(n^2)` per worker and `O(n^3)` overall.

## Key Takeaways

- The assignment problem asks for the minimum-cost one-to-one matching between `n` workers and `n` jobs; brute force costs `O(n!)`.
- The Hungarian (Kuhn-Munkres) algorithm maintains potentials `u[i] + v[j] <= C[i][j]` and augments a matching on equality edges, reaching the optimum in `O(n^3)` time.
- For the worked matrix, the optimal assignment is A-2, B-1, C-3 with total cost 2 + 6 + 1 = 9, verified both by enumerating all 6 permutations and by the row/column reduction.
- A perfect matching on zero entries after row and column reduction proves optimality, because every assignment costs at least the sum of the potentials.
- Rectangular problems are handled by padding with dummy rows or columns of zero cost, and maximisation by negating the costs.
