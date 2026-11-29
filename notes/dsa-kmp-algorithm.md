# KMP Algorithm (Knuth-Morris-Pratt)

KMP searches for a pattern inside a text in linear time. The naive approach re-checks characters it has already matched; KMP never moves the text pointer backwards — when a mismatch happens, it uses the pattern's own structure to decide how far the pattern can safely slide forward.

## Why Naive Search Is O(nm)

Naive matching compares the pattern against the text at every position. If the pattern is `AAAAAB` and the text is `AAAAAAAAAB`, each alignment matches five `A`s before failing on `B`, and the next alignment starts one position later and repeats the same five comparisons. In the worst case that is `O(n * m)` comparisons, where `n` is the text length and `m` is the pattern length.

The wasted work is obvious: after matching `AAAA` and failing, we already know the next four text characters are `A`. There is no reason to re-compare them.

## The Prefix Function (pi)

The prefix function `pi[i]` is the length of the longest proper prefix of `P[0..i]` that is also a suffix of `P[0..i]`. "Proper" means strictly shorter than the whole substring. It answers the only question KMP needs: after a mismatch at position `i`, how much of the pattern is still known to match?

```csharp
public static int[] ComputePrefixFunction(string pattern)
{
    int m = pattern.Length;
    int[] pi = new int[m];
    int k = 0; // length of current longest prefix-suffix match

    for (int i = 1; i < m; i++)
    {
        while (k > 0 && pattern[k] != pattern[i])
        {
            k = pi[k - 1]; // fall back to a shorter border
        }
        if (pattern[k] == pattern[i])
        {
            k++;
        }
        pi[i] = k;
    }
    return pi;
}
```

The `while` loop is the failure link: when the next character does not extend the current border, fall back to the border of the border, and so on. Each fallback strictly decreases `k`, and `k` increases at most once per `i`, so the whole construction is `O(m)`.

## Worked Example: pi for "ABABCABAB"

Pattern: `A B A B C A B A B` (indices 0–8).

| i | char | reasoning | pi[i] |
|---|---|---|---|
| 0 | A | base case | 0 |
| 1 | B | `A` vs `B` — no match | 0 |
| 2 | A | `A` vs `A` — match, k = 1 | 1 |
| 3 | B | `B` vs `B` — match, k = 2 | 2 |
| 4 | C | `A` (P[2]) vs `C` — fall back to k = 0, `A` vs `C` — no match | 0 |
| 5 | A | `A` vs `A` — match, k = 1 | 1 |
| 6 | B | `B` vs `B` — match, k = 2 | 2 |
| 7 | A | `A` (P[2]) vs `A` — match, k = 3 | 3 |
| 8 | B | `B` (P[3]) vs `B` — match, k = 4 | 4 |

pi = `[0, 0, 1, 2, 0, 1, 2, 3, 4]`.

Check the last entry by hand: the prefix of length 4 is `ABAB`, and the suffix of the whole pattern of length 4 is also `ABAB`. The prefix of length 5 would be `ABABC` vs suffix `BCABA` — not equal. So 4 is correct, and it is the longest border.

## Searching with the Prefix Function

```csharp
public static int Search(string text, string pattern)
{
    int[] pi = ComputePrefixFunction(pattern);
    int j = 0; // matched length of pattern so far

    for (int i = 0; i < text.Length; i++)
    {
        while (j > 0 && pattern[j] != text[i])
        {
            j = pi[j - 1]; // slide the pattern forward, keep i still
        }
        if (pattern[j] == text[i])
        {
            j++;
        }
        if (j == pattern.Length)
        {
            return i - pattern.Length + 1; // match starts here
        }
    }
    return -1;
}
```

The text pointer `i` never moves backwards, and `j` only moves forward or falls back along failure links. Total time is `O(n + m)`, space is `O(m)` for the pi array.

## Worked Example: Searching with a Skip

Text: `ABABABCABAB`, pattern: `ABABCABAB`.

- Align at 0: `A B A B` match, then text `A` vs pattern `C` — mismatch at j = 4. Naive search would restart at text position 1; KMP sets `j = pi[3] = 2`, keeping `i` where it is. The first two pattern characters (`AB`) are known to match the text just read.
- Continue from j = 2: text `A` vs pattern `A` — match, j = 3; text `B` vs pattern `B` — match, j = 4; text `C` vs pattern `C` — match, j = 5; then `A`, `B`, `A`, `B` all match, j = 9 = pattern length.
- Match found starting at index 2.

One failure link skipped the two alignments that naive search would have tried and re-compared character by character.

## When to Use It

- Searching for a pattern in a long text or stream, especially when the pattern has repeated prefixes (`AAAAAB`, `ABAB...`).
- Anywhere the naive worst case is reachable: log scanning, DNA sequence search, text editors.
- When a single pass matters: KMP processes each text character at most a constant number of times.

## Key Takeaways

- KMP runs in `O(n + m)` because the text pointer never moves backwards; the prefix function encodes how far the pattern can slide after a mismatch.
- `pi[i]` is the longest proper prefix of `P[0..i]` that is also a suffix — computed in `O(m)` with failure links.
- For `ABABCABAB`, pi is `[0, 0, 1, 2, 0, 1, 2, 3, 4]`; the final 4 means the border `ABAB` is preserved after a mismatch.
- The naive algorithm is `O(nm)` because it re-compares characters it has already matched.
- The same pi table powers the search: a mismatch at `j` becomes `j = pi[j - 1]` instead of restarting from zero.
