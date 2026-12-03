# Subset Sum with Dynamic Programming

## The Problem

Given a set of positive integers and a target sum, decide whether some subset of the numbers adds up to exactly the target. For example, with `nums = [3, 34, 4, 12, 5, 2]` and `target = 9`, the answer is true because `4 + 5 = 9` (and also `3 + 4 + 2 = 9`). The problem asks only for a yes/no answer, but the same table can be extended to recover one subset. Subset sum is NP-complete in general, yet the DP solution runs in time proportional to `n * target`, which is pseudo-polynomial: fast when the target is small, impractical when it is huge.

## The Boolean DP Table

Define `dp[i][s]` to mean: using only the first `i` numbers, some subset sums to `s`. The recurrence considers the `i`-th number (1-based, value `nums[i - 1]`) and asks whether the target is reachable with or without it:

```text
dp[0][0] = true                 (empty subset sums to 0)
dp[0][s] = false for s > 0      (no numbers, no positive sum)
dp[i][s] = dp[i-1][s]                                   (skip nums[i-1])
        OR (s >= nums[i-1] AND dp[i-1][s - nums[i-1]])  (take nums[i-1])
```

The answer is `dp[n][target]`. The table has `(n + 1)` rows and `(target + 1)` columns, so the time and space are both `O(n * target)`.

```csharp
public static bool SubsetSum(int[] nums, int target)
{
    int n = nums.Length;
    var dp = new bool[n + 1, target + 1];
    dp[0, 0] = true;

    for (int i = 1; i <= n; i++)
    {
        for (int s = 0; s <= target; s++)
        {
            dp[i, s] = dp[i - 1, s];
            if (s >= nums[i - 1] && dp[i - 1, s - nums[i - 1]])
                dp[i, s] = true;
        }
    }
    return dp[n, target];
}
```

## Worked Example: nums = [3, 34, 4, 12, 5, 2], target = 9

Build the table row by row, marking only the reachable sums. The value `34` and `12` are both larger than 9, so those rows change nothing.

| After processing | Reachable sums (0–9) |
|------------------|----------------------|
| (none) | {0} |
| 3 | {0, 3} |
| 34 | {0, 3} |
| 4 | {0, 3, 4, 7} |
| 12 | {0, 3, 4, 7} |
| 5 | {0, 3, 4, 5, 7, 8, 9} |
| 2 | {0, 2, 3, 4, 5, 6, 7, 8, 9} |

Check the step that first reaches 9: after processing `5`, the row adds `5` to every previously reachable sum, so `4 + 5 = 9` appears. Verify by hand: `4 + 5 = 9`, and both `4` and `5` are in the input. The final row also shows `3 + 4 + 2 = 9`, a second witness.

**Answer: `dp[6][9] = true`. One subset is `{4, 5}`.**

## Space-Optimised 1D Version

Each row only depends on the previous row, so one array of length `target + 1` is enough, provided the inner loop runs **backwards** from `target` down to `nums[i]`. Iterating backwards guarantees each number is used at most once: `dp[s - nums[i]]` still holds the previous row's value because that index has not been overwritten yet in this pass. Iterating forwards would reuse the same number many times and silently solve the unbounded (coin-change) variant instead.

```csharp
public static bool SubsetSum1D(int[] nums, int target)
{
    var dp = new bool[target + 1];
    dp[0] = true;

    foreach (int num in nums)
    {
        // Backwards: each number is used at most once.
        for (int s = target; s >= num; s--)
            dp[s] = dp[s] || dp[s - num];
    }
    return dp[target];
}
```

Trace the 1D version on the same input: after `3`, `dp = {0, 3}`; after `4`, `{0, 3, 4, 7}`; after `5`, `9` becomes true via `dp[9] = dp[9] || dp[4]`; the final value is the same `true`. Space drops from `O(n * target)` to `O(target)`.

## Complexity

| Version | Time | Space |
|---------|------|-------|
| 2D table | `O(n * target)` | `O(n * target)` |
| 1D optimised | `O(n * target)` | `O(target)` |

## Key Takeaways

- Define `dp[i][s]` as whether the first `i` numbers contain a subset summing to `s`; the recurrence is skip-or-take on the `i`-th number.
- For `nums = [3, 34, 4, 12, 5, 2]` and `target = 9`, the answer is true because `4 + 5 = 9` (also `3 + 4 + 2 = 9`).
- The 1D optimisation keeps one array and iterates the sum backwards, which is what stops a number from being reused in the same pass.
- Iterating the inner loop forwards instead of backwards changes the problem to unbounded subset sum, a silent and common bug.
- The running time is pseudo-polynomial `O(n * target)`: efficient for small targets, impractical when the target is very large.
