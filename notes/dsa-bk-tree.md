# BK-Trees: Fuzzy Search with the Triangle Inequality

A BK-tree (Burkhard–Keller tree) indexes items in a metric space so you can find
everything within a given distance of a query — the classic use is spell checking:
given a possibly misspelled word, find dictionary words within edit distance 1 or 2,
without comparing against every word in the dictionary.

## Metric spaces and edit distance

The only requirement is a distance function `d` that obeys the metric rules, in
particular the triangle inequality: `d(a, c) <= d(a, b) + d(b, c)`. Levenshtein edit
distance — the minimum number of single-character insertions, deletions, and
substitutions turning one string into another — is such a metric, which is why BK-trees
fit spell checking so well.

## Structure and insertion

Each node stores one word. Its children are keyed by their distance from the node's
word: the child on edge `k` is the root of a subtree where every word is exactly
distance `k` from this node. Insertion walks down from the root: compute the distance
to the current node, follow the edge with that distance if it exists, otherwise create
a new child on that edge.

## Worked example: building the tree

Insert, in order: `book`, `books`, `cook`, `look`, `boon`, `cake`.

- `book` becomes the root.
- `books`: d(book, books) = 1 (insert `s`). Child of root on edge 1.
- `cook`: d(book, cook) = 1 (substitute b→c). Edge 1 exists, so descend to `books`.
  d(books, cook) = 2 (substitute b→c, delete `s`). Child of `books` on edge 2.
- `look`: d(book, look) = 1 (b→l), descend. d(books, look) = 2 (b→l, delete `s`),
  descend to `cook`. d(cook, look) = 1 (c→l). Child of `cook` on edge 1.
- `boon`: d(book, boon) = 1 (k→n), descend. d(books, boon) = 2 (k→n, delete `s`),
  descend to `cook`. d(cook, boon) = 2 (c→b, k→n). Child of `cook` on edge 2.
- `cake`: d(book, cake) = 4 (b→c, o→a, o→k, k→e). Child of root on edge 4.

```text
book
|--1-- books
|      `--2-- cook
|             |--1-- look
|             `--2-- boon
`--4-- cake
```

## Search with pruning

To find all words within tolerance `t` of a query `q`, visit a node, compute
`d = d(q, node)`, and report the node if `d <= t`. Then the triangle inequality tells
you which children can possibly contain a match: a word `w` under edge `k` satisfies
`d(node, w) = k`, and if `d(q, w) <= t` then `|k - d| <= t` must hold. So you only
recurse into edges in the range `[d - t, d + t]` and prune everything else.

Search for `bok` with tolerance 1 (the user dropped an `o`):

1. Root `book`: d(bok, book) = 1 (insert `o`). Match. Recurse into edges
   `[1-1, 1+1] = [0, 2]`: edge 1 (`books`) yes; edge 4 (`cake`) is pruned — anything
   under it is distance 4 from `book`, so at least 4 - 1 = 3 from `bok`.
2. Node `books`: d(bok, books) = 2 (insert `o`, insert `s`). Not a match. Recurse into
   edges `[1, 3]`: edge 2 (`cook`) yes.
3. Node `cook`: d(bok, cook) = 2 (substitute b→c, insert `o`). Not a match. Recurse
   into edges `[1, 3]`: both edge 1 (`look`) and edge 2 (`boon`) qualify.
4. Node `look`: d(bok, look) = 2 (b→l, insert `o`). Not a match, no children.
5. Node `boon`: d(bok, boon) = 2 (insert `o`, substitute k→n). Not a match.

Result: only `book`, after computing 5 distances instead of 6 — and, more importantly,
the entire `cake` subtree was skipped without a single distance calculation. In a real
dictionary of 100,000 words with tolerance 1–2, that pruning is the difference between
a handful of comparisons and a full scan.

## When BK-trees work well — and when they do not

Pruning power depends on distances being spread out. With a small tolerance and a
metric whose values vary widely, most subtrees are pruned. As tolerance grows, the
`[d - t, d + t]` window widens until almost every child qualifies and the search
degenerates toward visiting the whole tree. Tree shape also depends on insertion order:
a root near the "centre" of the data (small average distance to everything) prunes
better than an outlier root.

Practical notes:

- The same structure works for any metric: Hamming distance for binary hashes,
  perceptual image hashes, even geographic distance for "places within X km" if the
  metric behaves.
- Deletion is awkward — removing a node orphans its subtrees, which must be
  reinserted. BK-trees suit mostly-static dictionaries.
- For large-scale fuzzy search, alternatives include SymSpell (precomputed deletes),
  n-gram inverted indexes, and Levenshtein automata over tries.

## Key Takeaways

- A BK-tree keys each child by its exact distance from the parent word.
- Search with tolerance `t` only follows edges in `[d - t, d + t]`, by the triangle
  inequality.
- It needs a true metric; Levenshtein distance qualifies, making BK-trees natural for
  spell checking.
- Small tolerances prune hard; large tolerances degenerate toward a full scan.
