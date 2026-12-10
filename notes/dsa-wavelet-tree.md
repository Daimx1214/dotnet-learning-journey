# Wavelet Trees

A wavelet tree is a data structure over an array of values from a
small alphabet that answers range queries — count of a value in a
range, k-th smallest in a range, count of values <= x — in
O(log sigma) time, where sigma is the alphabet size.

## Idea

Each node covers a value range [lo, hi]. Split at the midpoint:
elements <= mid go to the left child, the rest to the right child,
preserving original order (stable partition). The node stores a
bitmap: 0 for "went left", 1 for "went right". With rank queries on
the bitmap (count of 0s/1s in a prefix), any index range can be
mapped down to the child in O(1).

## Worked example

Array (1-indexed): `A = [3, 1, 4, 1, 5, 2, 4, 3]`, values in [1, 5].
Root split at mid = 3: values <= 3 go left, values > 3 go right.

```text
A       = 3 1 4 1 5 2 4 3
bitmap  = 0 0 1 0 1 0 1 0
left    = 3 1 1 2 3        (values <= 3, original order)
right   = 4 5 4            (values > 3, original order)
```

Check the bitmap by hand: 3->0, 1->0, 4->1, 1->0, 5->1, 2->0, 4->1,
3->0. Yes: `00101010`, with five 0s and three 1s, matching the child
sizes 5 and 3.

## Queries, verified by hand

**Count of value 1 in positions 1..6.** The subarray is
`[3, 1, 4, 1, 5, 2]`, which contains two 1s. Answer: **2**.
In the tree: value 1 is in the left half, so map range 1..6 through
the bitmap: zeros among the first 6 bits (`001010`) = 4, so the range
becomes 1..4 in the left child `[3, 1, 1, 2, 3]`, then recurse toward
value 1 the same way.

**Count of values <= 3 in positions 1..6.** Values: 3, 1, 4, 1, 5, 2;
those <= 3 are 3, 1, 1, 2. Answer: **4** — exactly the zero-count
computed above, since <= 3 is precisely the left child.

**3rd smallest in positions 2..7.** Subarray `[1, 4, 1, 5, 2, 4]`
sorted is `[1, 1, 2, 4, 4, 5]`, so the 3rd smallest is **2**.
In the tree: zeros in bitmap positions 2..7 (`010101`) = 3, so at
least 3 elements of the range are in the left (smaller) half; the
answer is the 3rd smallest of the mapped left range, and recursion
ends at value 2.

## Complexity

- Build: O(n log sigma) time, O(n log sigma) bits of bitmaps
  (n bits per level, log sigma levels).
- Count / k-th / quantile queries: O(log sigma) rank operations.
- With a succinct rank structure each rank is O(1).

## Pitfalls

- The partition must be **stable**; reordering breaks range mapping.
- Rank definitions (inclusive/exclusive prefix) are the classic
  off-by-one source; fix one convention and test it.
- Values must be compressed to a contiguous alphabet first if the
  original range is sparse.
- It is a static structure; updates need a balanced variant
  (wavelet trie / dynamic wavelet tree) at higher cost.

## Key Takeaways

- Wavelet trees split by value, storing one bitmap per node.
- Rank on bitmaps maps ranges down the tree in O(1) per level.
- Count, k-th smallest, and quantile queries run in O(log sigma).
- Example: in `[3,1,4,1,5,2,4,3]`, count of 1s in 1..6 is 2 and the
  3rd smallest in 2..7 is 2.
