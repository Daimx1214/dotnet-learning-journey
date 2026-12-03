# Longest Common Substring with Dynamic Programming

## Substring vs Subsequence

Two similar-sounding problems are easy to confuse. A **substring** must be contiguous: its characters appear consecutively in both strings. A **subsequence** only needs to preserve order, so its characters can have gaps. For `"ABABC"` and `"BABCA"` the longest common substring is `"BABC"` (length 4), while the longest common subsequence is also length 4 here (`"BABC"` again), but in general they differ: for `"ABCDE"` and `"ACE"`, the longest common subsequence is `"ACE"` (length 3) while the longest common substring is just `"A"` (length 1). The DP recurrences differ in one crucial place, and that difference is the whole lesson of this note.

## The DP Definition

Let `dp[i][j]` be the length of the longest common **suffix** of the prefixes `s1[0..i)` and `s2[0..j)` — that is, the longest match ending exactly at `s1[i - 1]` and `s2[j - 1]`. The recurrence is:

```text
dp[i][j] = dp[i-1][j-1] + 1   if s1[i-1] == s2[j-1]
dp[i][j] = 0                  otherwise
```

The `0` on a mismatch is the key difference from the subsequence problem: a mismatch breaks the current run, so the table resets instead of carrying a value forward. The answer is the maximum value anywhere in the table, and the substring itself is recovered by walking back from that cell while the values decrease by 1.

```csharp
public static (int Length, string Substring) LongestCommonSubstring(string s1, string s2)
{
    int m = s1.Length, n = s2.Length;
    var dp = new int[m + 1, n + 1];
    int best = 0, bestEnd = 0; // bestEnd is the end index in s1.

    for (int i = 1; i <= m; i++)
    {
        for (int j = 1; j <= n; j++)
        {
            if (s1[i - 1] == s2[j - 1])
            {
                dp[i, j] = dp[i - 1, j - 1] + 1;
                if (dp[i, j] > best)
                {
                    best = dp[i, j];
                    bestEnd = i;
                }
            }
            // Mismatch: dp[i, j] stays 0. The run is broken.
        }
    }
    return (best, s1.Substring(bestEnd - best, best));
}
```

## Worked Example: "ABABC" vs "BABCA"

Fill the table by hand. Rows are `s1 = ABABC`, columns are `s2 = BABCA`. Each cell is `dp[i-1][j-1] + 1` on a match, else `0`.

```text
       ""  B  A  B  C  A
  ""    0  0  0  0  0  0
  A     0  0  1  0  0  1
  B     0  1  0  2  0  0
  A     0  0  2  0  0  1
  B     0  1  0  3  0  0
  C     0  0  0  0  4  0
```

Verify the interesting cells: `dp[2][3] = 2` because `s1[1] = 'B'` matches `s2[2] = 'B'` and `dp[1][2] = 1` (`'A'` matching `'A'`), giving the run `"AB"`. `dp[4][3] = 3` extends it to `"BAB"`. `dp[5][4] = 4` extends it once more, because `s1[4] = 'C'` matches `s2[3] = 'C'` and `dp[4][3] = 3`, giving `"BABC"`. No cell reaches 5, so no longer common substring exists.

**Answer: the longest common substring is `"BABC"`, length 4.** It occurs in `"ABABC"` at indices 1–4 and in `"BABCA"` at indices 0–3.

## Contrast with Longest Common Subsequence

| | Longest common substring | Longest common subsequence |
|---|---|---|
| Must be contiguous | Yes | No |
| Recurrence on match | `dp[i-1][j-1] + 1` | `dp[i-1][j-1] + 1` |
| Recurrence on mismatch | `0` (run breaks) | `max(dp[i-1][j], dp[i][j-1])` (best so far survives) |
| Answer location | Maximum over the whole table | `dp[m][n]` (bottom-right cell) |
| Time / space | `O(m * n)` / `O(m * n)` | `O(m * n)` / `O(m * n)` |

The subsequence recurrence carries the best value forward across mismatches, so its answer sits in the bottom-right corner. The substring recurrence resets on a mismatch, so its answer is the largest value anywhere in the table, and the substring is found by walking back from that cell.

## Complexity

| Aspect | Bound |
|--------|-------|
| Time | `O(m * n)` |
| Space | `O(m * n)` for the full table; `O(min(m, n))` if only the length is needed, since each row depends only on the previous row |

## Key Takeaways

- A substring must be contiguous; a subsequence only preserves order. The two problems have different recurrences and different answers in general.
- Define `dp[i][j]` as the longest common suffix ending at `s1[i-1]` and `s2[j-1]`; on a mismatch the value resets to `0`, which is what enforces contiguity.
- For `"ABABC"` vs `"BABCA"` the table peaks at 4, giving the longest common substring `"BABC"` (length 4).
- The subsequence recurrence uses `max(dp[i-1][j], dp[i][j-1])` on a mismatch, so its answer lives in the bottom-right cell, while the substring answer is the maximum over the whole table.
- Both run in `O(m * n)` time; the substring version needs only `O(min(m, n))` space if only the length is required.
