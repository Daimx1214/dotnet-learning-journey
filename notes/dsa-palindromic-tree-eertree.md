# Palindromic Tree (Eertree)

## The Problem

Given a string `s` of length `n`, find all its distinct palindromic substrings. A naive enumeration checks all `O(n^2)` substrings, each in `O(n)` time. The palindromic tree (eertree) finds all distinct palindromes in `O(n)` time and `O(n)` space, with at most `n` distinct palindromes in any string.

The structure has one node per distinct palindromic substring, plus two roots: root `-1` representing the empty string of length `-1`, and root `0` representing the empty string of length `0`. Each node stores the palindrome's length and a suffix link to the longest proper palindromic suffix of that palindrome. Edges are labelled by the character added on both sides.

## Worked Example: "ababa"

Process the string left to right, maintaining the longest palindromic suffix ending at each position:

| Position | Char | Longest palindromic suffix | New distinct palindrome |
|----------|------|----------------------------|-------------------------|
| 0 | a | "a" | "a" |
| 1 | b | "b" | "b" |
| 2 | a | "aba" | "aba" |
| 3 | b | "bab" | "bab" |
| 4 | a | "ababa" | "ababa" |

The distinct palindromic substrings are "a", "b", "aba", "bab", "ababa": **5** in total. The tree has 5 palindrome nodes plus the 2 roots = **7 nodes**.

Suffix links (longest proper palindromic suffix):

| Node | Suffix link |
|------|-------------|
| "ababa" | "aba" |
| "aba" | "a" |
| "bab" | "b" |
| "a" | root 0 (empty) |
| "b" | root 0 (empty) |

Check: the proper palindromic suffixes of "ababa" are "aba" and "a", so the longest is "aba". The proper palindromic suffixes of "aba" are just "a". "bab" has proper palindromic suffix "b". Single characters link to the empty root.

Note that "aa" never appears, and of all substrings of "ababa" only the 5 above read the same forwards and backwards.

## Implementation

```csharp
// Eertree: counts distinct palindromic substrings in O(n).
sealed class Eertree
{
    private sealed class Node
    {
        public int Len;                 // palindrome length
        public int Link;                // suffix link (node index)
        public Dictionary<char, int> Next = new();
    }

    private readonly List<Node> _nodes = new();
    private readonly string _s;
    private int _last; // node of longest palindromic suffix so far

    public Eertree(string s)
    {
        _s = s;
        _nodes.Add(new Node { Len = -1, Link = 0 }); // root -1
        _nodes.Add(new Node { Len = 0, Link = 0 });  // root 0
        _last = 1;
        for (int i = 0; i < s.Length; i++) Add(i);
    }

    private void Add(int pos)
    {
        char c = _s[pos];
        int cur = _last;
        while (_s[pos - _nodes[cur].Len - 1] != c)
            cur = _nodes[cur].Link;

        if (_nodes[cur].Next.TryGetValue(c, out int existing))
        {
            _last = existing;
            return;
        }

        var node = new Node { Len = _nodes[cur].Len + 2 };
        _nodes.Add(node);
        int newIndex = _nodes.Count - 1;
        _nodes[cur].Next[c] = newIndex;

        if (node.Len == 1)
        {
            node.Link = 1; // single char links to empty root
        }
        else
        {
            int link = _nodes[cur].Link;
            while (_s[pos - _nodes[link].Len - 1] != c)
                link = _nodes[link].Link;
            node.Link = _nodes[link].Next[c];
        }
        _last = newIndex;
    }

    // Number of distinct palindromic substrings (excluding the 2 roots).
    public int DistinctCount => _nodes.Count - 2;
}
```

The walk up suffix links in `Add` looks expensive, but each step strictly shortens the candidate palindrome, and the total work amortises to `O(n)`.

## Complexity

| Aspect | Bound |
|--------|-------|
| Time | `O(n)` |
| Space | `O(n)` nodes, at most `n + 2` |
| Distinct palindromes | at most `n` |

## When to Use It

- Counting or enumerating distinct palindromic substrings, e.g. "how many different palindromes does this string contain?"
- Finding the longest palindromic substring (track the maximum node length while building).
- Palindromic factorisation problems, e.g. splitting a string into the fewest palindromes, where the suffix links give all palindromic suffixes ending at each position.

## Key Takeaways

- An eertree has one node per distinct palindromic substring plus two roots (lengths `-1` and `0`), so at most `n + 2` nodes.
- Each node's suffix link points to its longest proper palindromic suffix; walking these links finds where a new character extends a palindrome.
- For "ababa" there are exactly 5 distinct palindromic substrings ("a", "b", "aba", "bab", "ababa") and 7 nodes including the roots.
- Building is amortised `O(n)`: each suffix-link step shortens the candidate, so the total number of steps is linear.
- The same structure also yields the longest palindromic substring and all palindromic suffixes at every position.
