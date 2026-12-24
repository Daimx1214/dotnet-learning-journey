# Vertex Cover Approximation

A vertex cover of a graph is a set of vertices such that every edge has at
least one endpoint in the set. Finding the smallest one is NP-hard in
general, so for large graphs we settle for a provably good approximation.
The classic algorithm is almost embarrassingly simple: find a maximal
matching (a set of edges no two sharing a vertex, to which no more edges can
be added) and take both endpoints of every matched edge. That cover is at
most twice the size of the optimum, a 2-approximation, in linear time.

## How It Works

Scan the edges in any order. Whenever an edge has both endpoints still
unmatched, add it to the matching and mark both endpoints as covered; skip
edges touching an already covered vertex. At the end, every edge is covered:
an edge that was skipped had a covered endpoint, and matched edges have both
endpoints covered. For the proof, note the matched edges are disjoint, so any
vertex cover, including the optimal one, needs at least one distinct vertex
per matched edge. Hence |OPT| >= number of matched edges, while our cover has
exactly 2 vertices per matched edge, giving |cover| = 2|matching| <= 2|OPT|.

## Worked Example

Take vertices 1-5 with edges 1-2, 2-3, 3-4, 4-5, 2-4, scanned in that order:

- Edge 1-2: both free, match it. Covered: {1, 2}.
- Edge 2-3: 2 is covered, skip.
- Edge 3-4: both free, match it. Covered: {1, 2, 3, 4}.
- Edges 4-5 and 2-4: each touches a covered vertex, skip.

The matching is {1-2, 3-4} and the cover is {1, 2, 3, 4}, size 4. The true
optimum is {2, 4}, size 2, which covers all five edges. So this run hits the
worst-case ratio exactly: 4 = 2 x 2. A luckier edge order (matching 2-3 and
4-5 first, say) would still give size 4 here, but on many graphs the ratio is
well under 2; the guarantee is about the worst case, not the typical case.

```csharp
static HashSet<int> ApproxVertexCover(List<(int U, int V)> edges)
{
    var cover = new HashSet<int>();
    foreach (var (u, v) in edges)
    {
        if (!cover.Contains(u) && !cover.Contains(v))
        {
            cover.Add(u); // take both endpoints of the matched edge
            cover.Add(v);
        }
    }
    return cover;
}

// Edges (1,2),(2,3),(3,4),(4,5),(2,4) -> cover {1,2,3,4}, optimum is {2,4}.
```

## Complexity and Pitfalls

The algorithm is O(V + E) with a hash set or boolean array for covered
vertices. The factor 2 is not just an artifact of the proof: the example
above achieves it, and under standard complexity assumptions (the Unique
Games Conjecture) no polynomial algorithm beats 2 - epsilon for vertex cover,
so this simple method is essentially optimal among approximations. Do not
confuse maximal with maximum matching: the proof only needs maximality, and
computing a maximum matching would not improve the worst-case ratio. For
bipartite graphs the problem is polynomial exactly, via Konig's theorem
(minimum vertex cover = maximum matching), so approximation is unnecessary
there. Weighted vertex cover needs different methods, such as LP rounding,
which also achieves a factor of 2.

## Key Takeaways

- Take both endpoints of every edge in a maximal matching: a linear-time
  vertex cover.
- Disjoint matched edges force |OPT| >= |matching|, proving the cover is at
  most 2x optimal.
- The worked graph achieves the bound exactly: cover size 4 vs optimum 2.
- Bipartite graphs admit an exact polynomial solution via Konig's theorem.
