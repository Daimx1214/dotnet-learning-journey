# Word Break with Dynamic Programming

## The Problem

Given a string `s` and a dictionary of words, decide whether `s` can be segmented into a sequence of one or more dictionary words. For example, `s = "leetcode"` with dictionary `["leet", "code"]` can be split as `"leet" + "code"`, so the answer is true. The same string with dictionary `["leet", "cod"]` cannot be segmented, because after `"leet"` the remaining `"code"` is not a word and no other split works. The problem asks only for a yes/no answer, not for the segmentation itself, though the DP table can be extended to recover one.

## The DP Definition and Recurrence

Define `dp[i]` to mean: the prefix `s[0..i)` (the first `i` characters) can be segmented into dictionary words. The empty prefix is trivially segmentable, so `dp[0] = true`. For `i` from 1 to `n`, `dp[i]` is true if there is some split point `j < i` such that the prefix up to `j` is segmentable and the substring `s[j..i)` is a dictionary word:

```text
dp[0] = true
dp[i] = OR over j in [0, i) of (dp[j] AND s[j..i) is in the dictionary)
```

The answer is `dp[n]`. Checking every `j` for every `i` gives `O(n^2)` substring checks; with a `HashSet<string>` for the dictionary each check is `O(1)` on average for the lookup plus the cost of slicing the substring, so the standard statement of the complexity is `O(n^2)` time and `O(n)` space.

```csharp
public static bool WordBreak(string s, ISet<string> dict)
{
    int n = s.Length;
    var dp = new bool[n + 1];
    dp[0] = true;

    for (int i = 1; i <= n; i++)
    {
        for (int j = 0; j < i; j++)
        {
            // s[j..i) is the substring from index j, length i - j.
            if (dp[j] && dict.Contains(s.Substring(j, i - j)))
            {
                dp[i] = true;
                break;
            }
        }
    }
    return dp[n];
}
```

A common optimisation is to bound the inner loop by the maximum word length `L` in the dictionary, since no word longer than `L` can match. That reduces the work to `O(n * L)`.

## Worked Example 1: s = "leetcode", dict = ["leet", "code"]

Work through the table by hand. `n = 8`, `dp[0] = true`.

| `i` | Prefix `s[0..i)` | Check | `dp[i]` |
|-----|------------------|-------|---------|
| 1 | `l` | `dp[0]` and `"l"` in dict? No | false |
| 2 | `le` | `"le"` not in dict | false |
| 3 | `lee` | `"lee"` not in dict | false |
| 4 | `leet` | `dp[0]` and `"leet"` in dict? Yes | **true** |
| 5 | `leetc` | `j=4`: `dp[4]` true but `"c"` not in dict; no other `j` works | false |
| 6 | `leetco` | `j=4`: `"co"` not in dict | false |
| 7 | `leetcod` | `j=4`: `"cod"` not in dict | false |
| 8 | `leetcode` | `j=4`: `dp[4]` true and `"code"` in dict? Yes | **true** |

**Answer: `dp[8] = true`. Segmentation: `"leet" + "code"`.**

## Worked Example 2: s = "catsandog", dict = ["cats", "dog", "sand", "and", "cat"]

This is the classic case where a greedy scan fails: `"cats"` matches at the start, but the segmentation still fails.

| `i` | Prefix | Reasoning | `dp[i]` |
|-----|--------|-----------|---------|
| 1–2 | `c`, `ca` | No word | false |
| 3 | `cat` | `dp[0]` and `"cat"` in dict | **true** |
| 4 | `cats` | `dp[0]` and `"cats"` in dict | **true** |
| 5–6 | `catsa`, `catsan` | `j=3`: `"sa"`, `"san"` not in dict; `j=4`: `"a"`, `"an"` not in dict | false |
| 7 | `catsand` | `j=3`: `dp[3]` and `"sand"` in dict? Yes | **true** |
| 8 | `catsando` | `j=7`: `"o"` not in dict; `j=4`: `"ando"` not in dict; `j=3`: `"sando"` not in dict | false |
| 9 | `catsandog` | `j=7`: `dp[7]` true but `"og"` not in dict; `j=4`: `dp[4]` true but `"andog"` not in dict; `j=3`: `"sandog"` not in dict | false |

**Answer: `dp[9] = false`.** The trap is visible in the table: at `i = 7` the prefix `"catsand"` is segmentable (`"cat" + "sand"` or `"cats" + "and"`), but the remaining `"og"` is not a word, and no other split point rescues the full string.

## Complexity

| Aspect | Bound |
|--------|-------|
| Time | `O(n^2)` substring checks (`O(n * L)` with max word length `L`) |
| Space | `O(n)` for the `dp` array, plus the dictionary |

## Key Takeaways

- Define `dp[i]` as whether the first `i` characters can be segmented; `dp[0] = true` and the answer is `dp[n]`.
- The recurrence is `dp[i] = OR over j < i of (dp[j] AND s[j..i) in dict)`; the inner loop tries every possible last word.
- For `"leetcode"` with `["leet", "code"]` the table gives `dp[8] = true` via the split at `j = 4`.
- For `"catsandog"` the table gives `dp[9] = false`: the prefix `"catsand"` segments, but the leftover `"og"` matches no word and no other split works.
- Bounding the inner loop by the longest dictionary word reduces the time to `O(n * L)`, and the table can be extended with parent pointers to recover an actual segmentation.
