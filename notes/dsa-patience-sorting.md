# DSA: Patience Sorting and Longest Increasing Subsequence

Patience sorting is a card-game-inspired algorithm that finds the length of the longest increasing subsequence (LIS) of a sequence in O(n log n) time, beating the classic O(n²) dynamic programming approach. The name comes from the solitaire game Patience, where cards are dealt onto piles.

## The Pile Rule

Deal each value onto piles, left to right. Each value goes on the leftmost pile whose top card is greater than or equal to it; if no pile qualifies, start a new pile on the right. Only the top card of each pile matters, and the pile tops are always in increasing order from left to right — which is what makes binary search possible.

The key theorem: **the number of piles equals the length of the longest increasing subsequence.** Intuitively, each pile collects values that cannot extend each other, and a new pile is needed exactly when a value extends the best subsequence found so far.

## Worked Example

For `[3, 1, 4, 1, 5, 9, 2, 6]`, tracking pile tops after each value:

| Value | Pile tops after placing |
|-------|------------------------|
| 3 | [3] |
| 1 | [1] (placed on the 3 pile) |
| 4 | [1, 4] (new pile) |
| 1 | [1, 4] (placed on the first pile) |
| 5 | [1, 4, 5] |
| 9 | [1, 4, 5, 9] |
| 2 | [1, 2, 5, 9] (placed on the 4 pile) |
| 6 | [1, 2, 5, 6] (placed on the 9 pile) |

Four piles, so the LIS length is 4. Note the pile tops `[1, 2, 5, 6]` are not themselves a subsequence of the input in general — here they happen to appear in order, but that is luck, not a guarantee.

## Why Binary Search Works

Because pile tops stay sorted, finding the leftmost pile with top ≥ x is a lower-bound binary search: O(log n) per element, O(n log n) overall. In code you usually keep only the array of pile tops (`tails`), where `tails[k]` is the smallest possible ending value of an increasing subsequence of length k+1.

For a **strictly** increasing subsequence, replace the first top ≥ x (lower bound). For a **non-decreasing** subsequence (duplicates allowed), replace the first top > x (upper bound) instead.

## Reconstructing One LIS

Pile tops alone give only the length. To recover an actual subsequence, remember for each element a predecessor link: when x is placed on pile k (k > 0), its predecessor is the element currently on top of pile k−1. At the end, start from the top of the last pile and follow predecessor links backwards.

In the example: 6 was placed on the last pile while pile tops were `[1, 2, 5, 9]`, so 6's predecessor is 5; 5's predecessor is 4; 4's predecessor is 1. Reversed: **1, 4, 5, 6** — a valid increasing subsequence of length 4.

## Complexity and Comparison with DP

The classic dynamic programming solution computes, for each element, the LIS ending there by scanning all previous elements: O(n²) time. Patience sorting replaces that scan with a binary search over pile tops, giving O(n log n) time and O(n) extra space for the tails array (plus O(n) for predecessor links if you reconstruct). For n = 100,000 that is the difference between 10^10 and roughly 1.7 × 10^6 operations.

The same pile idea also solves the dual problem: the minimum number of decreasing subsequences needed to partition a sequence equals the length of its longest increasing subsequence (Dilworth's theorem), and the piles themselves give such a partition.

## Pitfalls

- Reading the final pile tops as "the LIS" is wrong in general; you need predecessor links.
- Using lower bound vs upper bound decides strict vs non-decreasing — mixing them up gives wrong answers on duplicates. In the example, the second 1 does not extend the first 1, which is correct for strict increase.
- The algorithm finds the length of one LIS, not how many LIS exist; counting them needs extra bookkeeping.
- An empty input has zero piles and LIS length 0; a strictly decreasing input always ends with a single pile, so its LIS length is 1.
- The predecessor of an element must be captured at placement time. Reading the previous pile's top at the end instead gives links that may not form a valid subsequence, because pile tops change as later elements arrive.

## Key Takeaways

- Deal each value onto the leftmost pile whose top is ≥ it (strict case); new pile if none.
- Number of piles = LIS length; sorted pile tops allow O(log n) placement via binary search, O(n log n) total.
- `tails[k]` is the smallest possible tail of an increasing subsequence of length k+1.
- Predecessor links to the previous pile's top reconstruct one actual LIS, e.g. 1, 4, 5, 6 for the example.
