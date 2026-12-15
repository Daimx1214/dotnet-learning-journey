# Prüfer Sequences: Encoding Labelled Trees

A Prüfer sequence encodes a labelled tree on n nodes as a sequence of
n - 2 labels. The encoding is a bijection: every tree gives a unique
sequence, and every sequence of length n - 2 over the labels gives a
unique tree. That one fact makes counting trees almost trivial.

## Encoding a tree

Repeat until two nodes remain: find the smallest-labelled leaf, append
its only neighbour's label to the sequence, and delete the leaf. A tree
on n nodes loses one node per step and stops at 2 nodes, so the
sequence has exactly n - 2 entries.

```text
while more than 2 nodes remain:
    leaf = smallest-labelled leaf
    append neighbour(leaf) to sequence
    remove leaf
```

## Degree from occurrences

A node's degree is 1 plus the number of times it appears in the
sequence:

```text
degree(v) = 1 + count of v in the Prüfer sequence
```

Each appearance records one edge to a deleted leaf; the +1 is the final
edge into the remaining tree. Leaves are exactly the labels that never
appear in the sequence, which is what makes decoding possible.

## Decoding, worked example

Decode the sequence [2, 2, 4] for n = 5, labels 1 to 5. First compute
degrees: 1 appears 0 times, 2 appears twice, 3 zero, 4 once, 5 zero, so
degrees are 1:1, 2:3, 3:1, 4:2, 5:1. (Check: degrees sum to 8 = 2(n-1),
as any tree requires.)

Decoding mirrors encoding: repeatedly take the smallest label with
degree 1 (a current leaf), connect it to the next sequence entry, and
decrement both degrees.

| Step | Sequence head | Smallest leaf | Edge added | Degrees after |
|------|---------------|---------------|------------|---------------|
| 1    | 2             | 1             | 1 - 2      | 2:2, 4:2      |
| 2    | 2             | 3             | 3 - 2      | 2:1, 4:2      |
| 3    | 4             | 2             | 2 - 4      | 4:1           |
| End  | (empty)       | 4 and 5 left  | 4 - 5      | all zero      |

Leaves start as 1, 3, 5. Smallest leaf 1 joins 2; then 3 joins 2,
dropping node 2's remaining degree to 1; then leaf 2 joins 4. The
sequence is exhausted with 4 and 5 remaining, so the final edge is 4 - 5.

The tree's edges are 1-2, 3-2, 2-4, 4-5: a path 1-2-4-5 with an extra
leaf 3 hanging off node 2. Degrees match the prediction: node 2 has
degree 3, node 4 degree 2, the rest degree 1.

A Python check of the same algorithm:

```python
import heapq

def decode(seq, n):
    degree = {i: 1 + seq.count(i) for i in range(1, n + 1)}
    leaves = [i for i in degree if degree[i] == 1]
    heapq.heapify(leaves)
    edges = []
    for s in seq:
        leaf = heapq.heappop(leaves)
        edges.append((leaf, s))
        degree[leaf] -= 1
        degree[s] -= 1
        if degree[s] == 1:
            heapq.heappush(leaves, s)
    edges.append((heapq.heappop(leaves), heapq.heappop(leaves)))
    return edges

print(decode([2, 2, 4], 5))  # [(1, 2), (3, 2), (2, 4), (4, 5)]
```

With a min-heap of leaves, both encoding and decoding run in
O(n log n); a pointer-scan variant achieves O(n).

## Cayley's formula

Sequences of length n - 2 over n labels number n^(n-2), and the encoding
is a bijection, so labelled trees on n nodes number n^(n-2) (Cayley's
formula); for n = 5 that is 5^3 = 125. The degree rule also gives refined
counts via the multinomial coefficient (n - 2)! / prod (d_i - 1)!.

## Pitfalls

- Prüfer sequences encode *labelled* trees only; unlabelled tree shapes
  are far fewer and counted differently.
- Forgetting the final edge between the last two nodes leaves the tree
  one edge short.
- The smallest-leaf rule must match between encoder and decoder; any
  consistent tie-breaking gives a bijection, but mixing rules does not.

## Key Takeaways

- A labelled tree on n nodes corresponds bijectively to a sequence of
  length n - 2.
- Degree equals 1 plus occurrences; absent labels are the leaves.
- Cayley's formula n^(n-2) falls straight out of counting sequences.
