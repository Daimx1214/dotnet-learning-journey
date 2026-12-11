# Boyer-Moore-Horspool String Search

Horspool's algorithm is a simplified Boyer-Moore string search: align
the pattern with the text, compare from the pattern's last character
backwards, and on a mismatch shift the pattern by a precomputed skip
table. It is short to implement and fast in practice on natural text.

## The skip table

For each character, record how far the pattern can shift when that
character appears under the pattern's last position. For a pattern
`P` of length `m`, every character defaults to a shift of `m`; for
characters occurring in `P[0..m-2]`, the shift is the distance from
their last occurrence to the end.

```csharp
static int[] BuildSkip(string pattern)
{
    var skip = new int[256];
    Array.Fill(skip, pattern.Length);
    for (int i = 0; i < pattern.Length - 1; i++)
        skip[pattern[i]] = pattern.Length - 1 - i;
    return skip;
}
```

Note the last character is excluded from the loop; including it would
allow a shift of 0 and an infinite loop.

## Searching

```csharp
static int Search(string text, string pattern)
{
    if (pattern.Length == 0) return 0;
    int[] skip = BuildSkip(pattern);
    int i = 0;
    while (i <= text.Length - pattern.Length)
    {
        int j = pattern.Length - 1;
        while (j >= 0 && text[i + j] == pattern[j]) j--;
        if (j < 0) return i;
        i += skip[text[i + pattern.Length - 1]];
    }
    return -1;
}
```

The shift depends only on the text character aligned with the
pattern's end, regardless of where the mismatch happened. That is
the simplification versus full Boyer-Moore, which also uses a
good-suffix rule.

## Where it fits

Horspool is a good default for searching a single pattern in a large
text, and variants of it power many library `indexOf` routines. For
many patterns at once, Aho-Corasick is the right tool; for streaming
with guaranteed linear time, KMP is safer.

## Pitfalls and complexity

- Worst case is O(n * m), e.g. text `aaaa...a` and pattern `baaa`:
  every alignment compares almost the whole pattern and shifts by 1.
- Average case is sublinear in comparisons, often around O(n / m)
  character checks on random text with a large alphabet.
- The 256-entry table assumes byte-sized characters; for Unicode use
  a dictionary with a default shift of `m`.
- An empty pattern should match at index 0 by convention; decide and
  document it.

## Key Takeaways

- Compare backwards, shift by the skip table: that is Horspool.
- The last pattern character is excluded when building the table.
- Excellent average speed, quadratic worst case on repetitive text.
- Use KMP for guaranteed linear time, Aho-Corasick for many patterns.
