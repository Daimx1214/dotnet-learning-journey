# Divide and Conquer DP Optimization

## The Problem

Another common DP shape is

```text
dp[k][j] = min over i < j of (dp[k-1][i] + C(i+1, j))
```

for example partitioning an array into `k` groups with a cost per group. Naively this is `O(k * n^2)`. Divide and Conquer optimization reduces it to `O(k * n log n)` when the argmin is monotone: `opt[k][j] <= opt[k][j+1]`, where `opt[k][j]` is the best split point for `dp[k][j]`.

If the optimum for `j` lies in `[L, R]`, then the optimum for the midpoint `mid` also lies in `[L, R]`, and once `opt[k][mid]` is known, the left half searches `[L, opt[k][mid]]` and the right half searches `[opt[k][mid], R]`. Each level of the recursion scans `O(n)` split points in total, and there are `O(log n)` levels per layer, giving `O(n log n)` per layer.

The monotonicity holds when the cost function satisfies the quadrangle inequality (`C` is quadrangle-inequality / Monge). Common valid costs: `C(i, j) = (sum of a[i..j])^2`, `C(i, j) = number of distinct elements in a[i..j]`, and `C(i, j) = j - i`. It does not hold for arbitrary costs.

## Worked Example: Partition into 2 Groups

Array `[1, 2, 3, 4]`, cost of a group = (sum of the group)^2. Partition into `k = 2` groups to minimise the total cost.

Layer 1 (one group): `dp[1][j] = (prefix sum of first j)^2`:

| j | Prefix sum | dp[1][j] |
|---|------------|----------|
| 1 | 1 | 1 |
| 2 | 3 | 9 |
| 3 | 6 | 36 |
| 4 | 10 | 100 |

Layer 2: `dp[2][j] = min over i < j of dp[1][i] + (sum of i+1..j)^2`:

| j | i = 1 | i = 2 | i = 3 | dp[2][j] | opt[2][j] |
|---|-------|-------|-------|----------|-----------|
| 2 | 1 + 2^2 = 5 | — | — | 5 | 1 |
| 3 | 1 + 5^2 = 26 | 9 + 3^2 = 18 | — | 18 | 2 |
| 4 | 1 + 9^2 = 82 | 9 + 7^2 = 58 | 36 + 4^2 = 52 | 52 | 3 |

Check each row by hand: for `j = 3`, splits are `[1] | [2,3]` = 1 + 25 = 26 and `[1,2] | [3]` = 9 + 9 = 18, so 18 wins. For `j = 4`: `[1] | [2,3,4]` = 1 + 81 = 82, `[1,2] | [3,4]` = 9 + 49 = 58, `[1,2,3] | [4]` = 36 + 16 = 52, so 52 wins with the split after index 3.

Monotonicity holds: `opt[2][2] = 1 <= opt[2][3] = 2 <= opt[2][4] = 3`. The divide-and-conquer recursion exploits this: computing `dp[2][3]` first finds `opt = 2`, so `dp[2][2]` only searches `i` in `[1, 2]` (in fact `[0, 2]`, effectively just `i = 1`) and `dp[2][4]` only searches `i` in `[2, 3]`.

## Implementation

```csharp
// Divide and Conquer DP optimization.
// dpPrev[i] = dp[k-1][i]; computes dpCurr[j] = min_i dpPrev[i] + C(i+1, j).
static void Compute(int l, int r, int optL, int optR,
    long[] dpPrev, long[] dpCurr, Func<int, int, long> cost)
{
    if (l > r) return;
    int mid = (l + r) / 2;
    long best = long.MaxValue;
    int bestK = -1;
    for (int i = optL; i <= Math.Min(mid - 1, optR); i++)
    {
        long value = dpPrev[i] + cost(i + 1, mid);
        if (value < best) { best = value; bestK = i; }
    }
    dpCurr[mid] = best;
    Compute(l, mid - 1, optL, bestK, dpPrev, dpCurr, cost);
    Compute(mid + 1, r, bestK, optR, dpPrev, dpCurr, cost);
}

// Driver for one layer: dpCurr[1..n], opt range starts at [0, n-1].
// Call Compute(1, n, 0, n - 1, dpPrev, dpCurr, cost);
```

## Complexity

| Aspect | Bound |
|--------|-------|
| Naive per layer | `O(n^2)` |
| Optimised per layer | `O(n log n)` |
| Total for `k` layers | `O(k n log n)` |
| Space | `O(n)` per layer (two rows) |

## When to Use It

- Partition an array into `k` contiguous groups minimising a quadrangle-inequality cost (squared sums, distinct counts, etc.).
- DP over sequences where the transition cost depends only on the segment `[i+1, j]` and the argmin is monotone.
- "Batch Scheduling" and "IOI 2002 Utopia" style problems. If monotonicity fails, the optimisation silently returns wrong answers, so prove or test it on small inputs first.

## Key Takeaways

- Divide and Conquer DP optimization applies when `opt[k][j] <= opt[k][j+1]`, i.e. the best split point moves monotonically.
- Computing the midpoint first and recursing on the two halves with narrowed search ranges gives `O(n log n)` per layer instead of `O(n^2)`.
- In the worked example, partitioning `[1, 2, 3, 4]` into 2 groups with squared-sum cost gives 52, split `[1,2,3] | [4]`, and the optima `1, 2, 3` are monotone.
- The cost must satisfy the quadrangle inequality; squared segment sums and distinct-element counts do, arbitrary costs may not.
- Only two DP rows need to be kept, so the space is `O(n)` regardless of `k`.
