# House Robber — Dynamic Programming

A row of houses holds `nums[i]` money each. Rob a house and its
neighbours become off-limits — the alarm trips if two adjacent
houses are robbed on the same night. Maximize the total. It is the
smallest DP problem that teaches the core move: define the state as
"the best answer up to this point", and let each step choose between
taking the current item or skipping it.

## The Recurrence

Let `dp[i]` be the best total using houses `0..i`. At house `i`
there are two choices:

- **Skip it:** the answer stays `dp[i-1]`.
- **Rob it:** gain `nums[i]`, but the previous house is forbidden,
  so the answer is `dp[i-2] + nums[i]`.

```
dp[i] = max(dp[i-1], dp[i-2] + nums[i])
```

Only the previous two values are needed, so the space collapses
from O(n) to O(1).

```csharp
static int Rob(int[] nums)
{
    int prev2 = 0; // dp[i-2]: best up to two houses back.
    int prev1 = 0; // dp[i-1]: best up to the previous house.

    foreach (int money in nums)
    {
        int current = Math.Max(prev1, prev2 + money);
        prev2 = prev1;
        prev1 = current;
    }
    return prev1;
}
```

## Worked Example

```
nums = [2, 7, 9, 3, 1]

house 2: max(0, 0+2) = 2        -> prev1=2
house 7: max(2, 0+7) = 7        -> prev1=7
house 9: max(7, 2+9) = 11       -> prev1=11
house 3: max(11, 7+3) = 11      -> prev1=11
house 1: max(11, 11+1) = 12     -> prev1=12

Answer: 12 (rob houses 2, 9 and 1).
```

## The Circular Variant

When the houses form a circle, the first and last houses are
neighbours too — robbing both is forbidden. The problem splits
into two linear cases:

- Rob houses `0..n-2` (skip the last), or
- Rob houses `1..n-1` (skip the first).

Take the maximum of the two. The same split handles any "circular"
version of a linear DP.

```csharp
static int RobCircular(int[] nums)
{
    if (nums.Length == 1) return nums[0];
    return Math.Max(
        RobRange(nums, 0, nums.Length - 2),
        RobRange(nums, 1, nums.Length - 1));
}

static int RobRange(int[] nums, int start, int end)
{
    int prev2 = 0, prev1 = 0;
    for (int i = start; i <= end; i++)
    {
        int current = Math.Max(prev1, prev2 + nums[i]);
        prev2 = prev1;
        prev1 = current;
    }
    return prev1;
}
```

## The Pattern Behind It

House Robber is the template for a whole family of "take it or
skip it" problems:

- **Climbing stairs:** `dp[i] = dp[i-1] + dp[i-2]` — count ways
  instead of maximizing.
- **Maximum subarray (Kadane):** the choice is "extend the running
  sum or restart here".
- **Delete and earn:** the same recurrence on a frequency table —
  taking a value forbids its neighbours.
- **Paint house / min cost climbing stairs:** the same shape with
  costs instead of rewards.

Whenever the decision at position `i` only depends on the last one
or two positions, the DP table is one row and the space is O(1).
The hard part is never the code — it is naming the state so the
recurrence is obvious. Here the state is "best total so far", and
the recurrence writes itself.

## Key Takeaways

- The state is "best total so far": `dp[i] = max(dp[i-1],
  dp[i-2] + nums[i])` — skip the house, or rob it and skip its
  neighbour.
- Only the previous two values are needed, so the space is O(1).
- The circular variant splits into two linear cases: skip the last
  house, or skip the first.
- House Robber is the template for every "take it or skip it"
  problem — climbing stairs, delete and earn, paint house.
- The hard part is naming the state so the recurrence writes
  itself; the code follows from it.
