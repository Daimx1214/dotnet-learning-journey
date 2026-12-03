# Suffix Tree Basics

## What a Suffix Tree Is

A suffix tree is a compressed trie containing every suffix of a text. For a text of length `n` (including a unique terminator such as `$` that appears nowhere else), the tree has at most `2n - 1` nodes and `2n - 2` edges, so it uses linear space even though the text has `n` suffixes whose total length is quadratic. Each edge is labelled with a substring of the text, stored as a pair of indices into the text rather than a copy of the characters, which is what keeps the space linear. Every suffix corresponds to a path from the root to a leaf, and every substring of the text corresponds to a path starting at the root.

## Ukkonen's Algorithm

Ukkonen's algorithm builds the tree online, left to right, in `O(n)` time for a fixed-size alphabet. It processes one character at a time and maintains the invariant that after phase `i`, the tree contains all suffixes of the prefix `text[0..i]`. Each phase extends all existing suffixes by the new character, using three rules:

- **Rule 1:** the new character extends a path that ends at a leaf; leaves implicitly grow, so this costs nothing.
- **Rule 2:** a new leaf must be created, either at the root or by splitting an edge.
- **Rule 3:** the path already exists, so nothing is added in this phase.

Two tricks make the whole build linear. The *active point* (active node, active edge, active length) remembers where the next insertion starts instead of walking down from the root each time. *Suffix links* connect an internal node representing string `x + c` to the node representing `x`, letting the algorithm jump to the next suffix to extend in amortised constant time. A phase ends early as soon as Rule 3 fires, because every remaining suffix in that phase is already present.

```text
Text: banana$
Phase 1: a$        -> tree holds "a$"
Phase 2: na$       -> adds "na$", "a$"
Phase 3: ana$      -> adds "ana$", "na$", "a$"
...
Phase 7: banana$   -> tree holds all 7 suffixes:
  banana$, anana$, nana$, ana$, na$, a$, $
```

## Suffix Links

A suffix link is a pointer from an internal node `v` (representing string `s`) to the node representing the longest proper suffix of `s`. Suffix links turn the tree into a small automaton: while inserting, the algorithm follows the link of the last created internal node instead of restarting from the root, which is what keeps each phase amortised `O(1)`. The root's suffix link points to itself. In the `banana$` tree, the internal node for `"ana"` links to the node for `"na"`, which links to the node for `"a"`, which links to the root.

## Applications

- **Pattern search:** walk down the tree following the pattern's characters. If the walk succeeds, the pattern occurs in the text; the leaves under the stopping point give every occurrence position. Search costs `O(m)` for a pattern of length `m`, independent of the text length `n`.
- **Longest repeated substring:** the deepest internal node in the tree (greatest string depth) represents the longest string that occurs at least twice. Its depth is the answer, and the subtree leaf count gives the occurrence count.
- **Longest common substring** of two texts: build a generalised suffix tree for both texts and find the deepest internal node whose subtree contains leaves from both texts.
- **Finding all repeated substrings, palindromes and tandem repeats** can all be reduced to tree traversals once the tree exists.

## Worked Example: Text "banana$"

The suffixes of `banana$` are: `banana$`, `anana$`, `nana$`, `ana$`, `na$`, `a$`, `$`.

| Substring | Occurrences | Positions |
|-----------|-------------|-----------|
| `ana`     | 2           | 1 and 3 (0-based) |
| `na`      | 2           | 2 and 4 |
| `a`       | 3           | 1, 3, 5 |
| `nana`    | 1           | 2 |
| `anana`   | 1           | 1 |

Check `ana` by hand: `b`**`ana`**`na$` (starting at index 1) and `ban`**`ana`**`$` (starting at index 3). No longer string repeats: `nana` occurs only once (index 2), and `anana` occurs only once (index 1). The deepest internal node is therefore the node for `ana`, at string depth 3.

**Answer: the longest repeated substring of `banana$` is `"ana"`, length 3.**

## Complexity

| Operation | Time |
|-----------|------|
| Build (Ukkonen) | `O(n)` |
| Pattern search | `O(m)` |
| Longest repeated substring | `O(n)` (one tree walk) |
| Space | `O(n)` nodes and edges |

The `O(n)` build assumes a constant-size alphabet. With a large alphabet the bound becomes `O(n log sigma)` if child edges are stored in a sorted structure, or `O(n)` expected time with a hash table per node.

## Key Takeaways

- A suffix tree stores all `n` suffixes of a text in `O(n)` space by compressing shared prefixes and labelling edges with index pairs.
- Ukkonen's algorithm builds the tree in `O(n)` time using the active point, suffix links, and the rule-3 early exit.
- Pattern search costs `O(m)`, independent of the text length, and the leaves below the match give all occurrence positions.
- The longest repeated substring is the string labelling the deepest internal node; for `banana$` it is `"ana"` (length 3).
- Suffix links are the mechanism that makes the linear build possible, jumping from one suffix extension to the next instead of restarting at the root.
