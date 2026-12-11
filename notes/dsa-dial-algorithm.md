# Dial's Algorithm (Bucket Dijkstra)

Dijkstra's algorithm needs a priority queue to repeatedly extract the
unsettled vertex with the smallest distance. When edge weights are
small non-negative integers, Dial's algorithm replaces the heap with
an array of buckets indexed by distance, giving a simpler and often
faster implementation.

## Why buckets work

If the maximum edge weight is `C` and there are `V` vertices, no
shortest path exceeds `C * (V - 1)`. Maintain buckets
`0 .. C * (V - 1)`, each holding vertices whose current tentative
distance equals the bucket index. A pointer `d` sweeps upward; the
first non-empty bucket contains the next vertex to settle, exactly
like Dijkstra's extract-min.

## The algorithm

```text
dist[source] = 0; buckets[0].add(source)
d = 0
while buckets not all empty:
    while buckets[d] is empty: d += 1
    u = buckets[d].pop()
    if dist[u] != d: continue        // stale entry
    for each edge (u, v, w):
        if dist[u] + w < dist[v]:
            dist[v] = dist[u] + w
            buckets[dist[v]].add(v)
```

Vertices can sit in several buckets after repeated relaxations; the
`dist[u] != d` check discards stale copies, the same lazy-deletion
trick used with a binary heap. A circular bucket array of size
`C * V + 1` (or `C + 1` variants with care) avoids allocating the
full range when `C` is large.

## When to choose it

Dial's algorithm shines when `C` is tiny, for example weights in
`0..9` on a grid, or `1..5` road classes. It is also the mental model
behind 0-1 BFS, which is the special case `C = 1` using a deque
instead of buckets.

## Pitfalls and complexity

- Negative weights break it, exactly as they break Dijkstra; use
  Bellman-Ford there.
- Time is O(C * V + E): the sweep over empty buckets costs `C * V`
  even if the graph is sparse. With large `C` a binary heap's
  O((V + E) log V) wins.
- Memory is O(C * V) for the naive bucket array; use a circular
  buffer or a radix heap when that is too much.
- Zero-weight edges are fine; the vertex lands in the current bucket
  and is settled in the same sweep position.

## Key Takeaways

- Dial's algorithm is Dijkstra with buckets instead of a heap, valid
  for small non-negative integer weights.
- The distance pointer only moves forward, so each bucket is visited
  once: O(C * V + E) time.
- Stale bucket entries are skipped by checking `dist[u] == d`.
- 0-1 BFS is the `C = 1` special case using a deque.
