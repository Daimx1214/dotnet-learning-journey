# van Emde Boas Tree

A van Emde Boas (vEB) tree stores integer keys from a fixed
universe {0, 1, ..., u-1} and supports insert, delete, membership,
successor, predecessor, minimum, and maximum all in O(log log u)
time. That beats the O(log n) of a balanced search tree when the
universe is huge but keys are dense enough to justify the
structure — for u = 2^32, log2 log2 u is just 5.

## Structure: Summary and Clusters

Split the universe into sqrt(u) clusters, each of size sqrt(u). A
key x lives in cluster high(x) = x / sqrt(u) at position
low(x) = x mod sqrt(u). The node stores:

- `min` and `max` directly, so both are O(1) and are not stored
  again inside the clusters.
- One child vEB tree per cluster, each over a universe of size
  sqrt(u).
- A `summary` vEB tree over sqrt(u) elements recording which
  clusters are non-empty.

Every operation recurses into either one cluster or the summary,
never both in a way that doubles the work, giving the recurrence
T(u) = T(sqrt(u)) + O(1), which solves to O(log log u). The trick
that keeps insert to one recursive path: inserting into an empty
cluster only updates the summary and sets the cluster's min/max,
instead of recursing into the cluster as well.

## Worked Example

Let u = 16, so sqrt(u) = 4: four clusters of four slots each, and
a 4-bit summary. Insert 3, 5, and 11:

- 3 = cluster 0, offset 3. 5 = cluster 1, offset 1.
  11 = cluster 2, offset 3.
- Summary bits for clusters 0, 1, 2 are set; cluster 3 is empty.
  The overall min 3 and max 11 are stored at the root.

Successor of 5: inside cluster 1 there is no offset larger than 1,
so consult the summary for the next non-empty cluster after 1,
which is cluster 2; its minimum offset is 3, giving
2 * 4 + 3 = 11. Predecessor of 5 works symmetrically: nothing
smaller in cluster 1, previous non-empty cluster is 0, its maximum
offset is 3, giving 0 * 4 + 3 = 3. Membership of 11 is one step:
cluster 2, offset 3, present.

## The Memory Cost

The catch is space: a naive vEB tree uses O(u) memory regardless
of how few keys are stored, because every cluster exists whether
or not it holds anything. For u = 2^32 that is billions of slots —
infeasible. Two standard escapes:

- Hash the clusters: store only non-empty clusters in a hash
  table, giving O(n) space with expected O(log log u) operations.
- Use an x-fast or y-fast trie, related structures with O(n) or
  O(n log u) space and similar query times.

The classic structure also wants u to be a power of two (ideally
of the form 2^(2^k) so repeated square roots stay exact), and keys
must be integers in range — arbitrary comparable objects do not
fit.

## Pitfalls and When to Use

- Compare against O(log n) honestly: with n = 1,024 keys a
  balanced BST needs about 10 comparisons, while vEB over 2^32
  needs about 5 levels but with far larger constants and memory.
  vEB wins when n is large relative to log u.
- Keys outside [0, u) are simply not representable; remapping
  sparse keys into the universe is the caller's problem.
- Implementation complexity is high (min/max special cases,
  summary maintenance on delete); it is a specialist structure,
  not a default set.
- Good fits: dense integer key spaces, IP routing-style lookups,
  and algorithms needing fast successor queries over bounded
  integers.

## Key Takeaways

- vEB trees give O(log log u) insert, delete, member, successor,
  and predecessor over a universe of size u.
- The universe splits into sqrt(u) clusters plus a summary tree
  marking non-empty clusters.
- Min and max are stored at each node for O(1) access.
- Naive space is O(u); hashing the clusters brings it to O(n).
- It beats balanced BSTs only when the key space suits it.
