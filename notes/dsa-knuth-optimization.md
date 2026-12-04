# Knuth Optimization

## The Problem

A common dynamic programming shape is

```text
dp[i][j] = min over k in [i, j-1] of (dp[i][k] + dp[k+1][j]) + C(i, j)
```

which costs `O(n^3)` because there are `O(n^2)` states and `O(n)` split points each. Knuth optimization reduces this to `O(n^2)` when the cost function satisfies the quadrangle inequality and monotonicity, and the optimal split point is monotone: `opt[i][j-1] <= opt[i][j] <= opt[i+1][j]`, where `opt[i][j]` is the smallest `k` achieving the minimum. Then each state only tries `k` in `[opt[i][j-1], opt[i+1][j]]`, and the total work telescopes to `O(n^2)`.

The conditions: `C` must satisfy the quadrangle inequality `C(a, c) + C(b, d) <= C(a, d) + C(b, c)` for `a <= b <= c <= d`, and monotonicity `C(b, c) <= C(a, d)` for `a <= b <= c <= d`. Classic cases: optimal binary search tree, optimal matrix chain multiplication with a suitable cost, and "strange printer" / stone merging where `C(i, j)` is the sum of weights in `[i, j]`.

## Worked Example: Stone Merging

Merge stones with weights `[1, 2, 3]` (1-based indices 1..3). Merging two adjacent piles costs the sum of their weights, and `C(i, j) = prefix[j] - prefix[i-1]`.

Length-2 intervals:

| Interval | Splits | dp |
|----------|--------|----|
| [1, 2] | k=1: 0 + 0 + 3 | 3 |
| [2, 3] | k=2: 0 + 0 + 5 | 5 |

Interval [1, 3], total weight 6:

| Split k | dp[1][k] + dp[k+1][3] + 6 | Total |
|---------|---------------------------|-------|
| 1 | 0 + 5 + 6 | 11 |
| 2 | 3 + 0 + 6 | 9 |

So `dp[1][3] = 9` with `opt[1][3] = 2`. Monotonicity check: `opt[1][2] = 1 <= opt[1][3] = 2 <= opt[2][3] = 2`. The inequality holds, so when computing `dp[1][3]` the search over `k` could have been restricted to `[opt[1][2], opt[2][3]] = [1, 2]` — here that is the full range anyway, but for longer intervals the window shrinks dramatically.

Verify the answer by hand: merge stones 1 and 2 first (cost 3, pile of weight 3), then merge with stone 3 (cost 6): total 9. Merge stones 2 and 3 first (cost 5, pile of weight 5), then merge with stone 1 (cost 6): total 11. Minimum is 9, matching the DP.

## Implementation

```csharp
// Knuth-optimised interval DP. cost(i, j) must satisfy the quadrangle
// inequality and monotonicity; opt[i][j] is the argmin split.
static int KnuthDp(int n, Func<int, int, int> cost)
{
    var dp = new int[n + 2, n + 2];
    var opt = new int[n + 2, n + 2];
    for (int i = 1; i <= n; i++)
    {
        dp[i, i] = 0;
        opt[i, i] = i;
    }

    for (int len = 2; len <= n; len++)
    {
        for (int i = 1; i + len - 1 <= n; i++)
        {
            int j = i + len - 1;
            dp[i, j] = int.MaxValue;
            int lo = opt[i, j - 1];
            int hi = opt[i + 1, j];
            for (int k = lo; k <= Math.Min(hi, j - 1); k++)
            {
                int value = dp[i, k] + dp[k + 1, j] + cost(i, j);
                if (value < dp[i, j])
                {
                    dp[i, j] = value;
                    opt[i, j] = k;
                }
            }
        }
    }
    return dp[1, n];
}
```

The inner loop runs over `opt[i+1][j] - opt[i][j-1] + 1` values. Summed over all `i` for a fixed length, these ranges telescope: the total is `O(n)` per length, hence `O(n^2)` overall.

## Complexity

| Aspect | Bound |
|--------|-------|
| Naive interval DP | `O(n^3)` time |
| Knuth-optimised | `O(n^2)` time |
| Space | `O(n^2)` for `dp` and `opt` |

## When to Use It

- Optimal binary search tree: minimise expected search cost given key frequencies.
- Stone merging / file merging with adjacent-only merges and additive cost.
- Optimal matrix chain multiplication in its Knuth-applicable form.
- Whenever the DP has the `dp[i][k] + dp[k+1][j] + C(i, j)` shape: first check the quadrangle inequality on paper before applying the optimisation — applying it to a cost that violates the conditions silently gives wrong answers.

## Key Takeaways

- Knuth optimization applies when the optimal split point is monotone: `opt[i][j-1] <= opt[i][j] <= opt[i+1][j]`.
- The cost function must satisfy the quadrangle inequality and monotonicity; verify this before using the optimisation.
- In the worked example, weights `[1, 2, 3]` give `dp[1][3] = 9` with `opt[1][3] = 2`, and the monotonicity check `1 <= 2 <= 2` holds.
- Restricting each state's split search to `[opt[i][j-1], opt[i+1][j]]` drops the complexity from `O(n^3)` to `O(n^2)`.
- Never apply it blindly: a cost function that breaks the conditions produces a wrong answer with no error.
