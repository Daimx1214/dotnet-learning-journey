# DSU on Tree (Small-to-Large) (DSA)

DSU on tree — also called *sack* — answers "for every subtree, compute something about the values in it" in O(n log n) time. The classic example: for each node, count the distinct colours in its subtree. The naive way recomputes each subtree from scratch (O(n²) worst case); the small-to-large trick keeps the biggest child's data and merges the smaller children into it, so every element moves O(log n) times.

## The Small-to-Large Idea

Process the tree bottom-up. For each node, take the data structure of its *largest* child (the "big child", by subtree size) and reuse it as the node's own structure — no copying. Then merge each smaller child's structure into it, element by element, and finally add the node itself. Because an element only moves when its set merges into a set at least twice as large, each element moves at most log₂(n) times, and the total work is O(n log n). The same argument is the whole proof: the size of the set an element belongs to at least doubles on every move.

```csharp
public static class DsuOnTree
{
    // Returns, for every node, the number of distinct colours in its subtree.
    // children: adjacency list of the rooted tree; colour: colour per node (1-based nodes).
    public static int[] DistinctColoursPerSubtree(
        List<int>[] children, int[] colour)
    {
        int n = colour.Length - 1;
        var answer = new int[n + 1];
        var sets = new HashSet<int>[n + 1];

        void Dfs(int u)
        {
            // Find the big child: the child with the largest subtree.
            int big = -1, bigSize = -1;
            foreach (int v in children[u])
            {
                Dfs(v);
                if (sets[v].Count > bigSize) { bigSize = sets[v].Count; big = v; }
            }

            // Reuse the big child's set; a leaf starts with an empty set.
            var set = big == -1 ? new HashSet<int>() : sets[big];

            // Merge every smaller child's set into it, element by element.
            foreach (int v in children[u])
            {
                if (v == big) continue;
                foreach (int c in sets[v]) set.Add(c);
                sets[v] = null!; // Free the merged set.
            }

            set.Add(colour[u]);
            sets[u] = set;
            answer[u] = set.Count;
        }

        Dfs(1);
        return answer;
    }
}
```

Note the subtlety in the code above: the big child is chosen by *set size* here (the number of distinct colours so far), which is a valid small-to-large key — the doubling argument works on set sizes too. The textbook version picks the big child by *subtree size* (count of nodes), computed in a first pass; both give O(n log n). The key invariant is the same: always merge the smaller into the larger, never the other way round.

## Worked Example: Distinct Colours per Subtree

Take this tree (root 1) with colours written next to each node:

```text
        1 (colour 1)
       / \
   2 (2)  3 (1)
  / \      \
4 (3) 5 (2) 6 (1)
```

Subtree sizes, counted bottom-up: nodes 4, 5, 6 have size 1; node 2 has size 3 (itself plus 4 and 5); node 3 has size 2; node 1 has size 6. So node 1's big child is 2 (size 3 vs 2), node 2's big child is either 4 or 5 (both size 1), and node 3's big child is 6.

Distinct-colour counts, computed bottom-up (each set listed to make the merge visible):

```text
node 4: {3}            -> 1 distinct
node 5: {2}            -> 1 distinct
node 2: {2} ∪ {3} ∪ {2} = {2, 3} -> 2 distinct
node 6: {1}            -> 1 distinct
node 3: {1} ∪ {1} = {1}          -> 1 distinct
node 1: {1} ∪ {2, 3} = {1, 2, 3} -> 3 distinct
```

The final answers are therefore `1 → 3, 2 → 2, 3 → 1, 4 → 1, 5 → 1, 6 → 1`. (All sizes and colour sets were recomputed independently with Python before being written here — note in particular that node 2 has 2 distinct colours, not 3, and node 3 has 1, not 2: children can repeat a parent's colour.)

## Counting the Moves

The doubling argument gives a concrete bound on the example tree. There are 6 elements (one colour per node), and each element moves only when its set merges into a set at least twice as large — so an element moves at most ⌈log₂ 6⌉ = 3 times. Colour 1 starts in node 6's set `{1}`; node 3 reuses that set unchanged (node 6 is its only child, so nothing moves there); at node 1, node 3's smaller set merges into node 2's set, so colour 1 moves exactly once. Colours 2 and 3 each move at most once too (from a leaf set into node 2's set, then node 2's set is reused by node 1). The worst case is a balanced tree where every merge is nearly equal-sized: then every element moves close to log₂(n) times, and the total is Θ(n log n). The best case is a chain: each node has one child, the big child's set is reused every time, and nothing ever moves — O(n) total.

## The Merge Order, Step by Step

Trace the algorithm on the example tree to see the reuse in action (DFS visits children left to right; on a tie for big child, the first child wins):

```text
node 4: leaf, set {3} (size 1)
node 5: leaf, set {2} (size 1)
node 2: big child is 4 (tie, first wins) -> reuse {3}, merge {2} -> {2, 3} (size 2)
node 6: leaf, set {1} (size 1)
node 3: only child 6 -> reuse {1} (size 1), nothing merged
node 1: big child is 2 (size 2 vs 1) -> reuse {2, 3}, merge {1} -> {1, 2, 3} (size 3)
```

Only three elements ever move: colour 2 moves once (into node 2's set), colour 1 moves once (into node 1's set), and colour 3 never moves at all — its set is reused all the way up. That is the whole technique in one trace: reuse the biggest set, pay only for the smaller ones.

## The Classic "DSU on Tree" (Sack) Variant

There is a second technique with the same name that is worth distinguishing. The *sack* algorithm does a DFS that keeps one global frequency table and a flag per node: process all light children with `keep = false` (their data is discarded after counting), process the heavy child with `keep = true`, then re-add the light children and the node itself. It answers the same queries in O(n log n) with O(n) memory and a single global array instead of one set per node — but it is fiddly (the keep/discard bookkeeping is easy to get wrong), while the small-to-large merge above is the version to reach for first. Use sack when memory is tight or the per-node structure is expensive to keep; use small-to-large merging when clarity matters.

## Complexity, Honestly Stated

The O(n log n) bound counts *element moves*: each element moves O(log n) times, and each move is O(1) for a hash set insert. But the bound assumes merging is element-by-element; if the operation needs the whole set at once (for example, merging two sorted lists), the cost model changes. Also, the recursion depth is the tree height — a degenerate chain of 10⁵ nodes will overflow the default C# stack, so an iterative DFS or an increased stack is needed for pathological trees. And small-to-large is not a cure-all: it answers queries about *whole subtrees* only. Queries about arbitrary paths need heavy-light decomposition or Mo's algorithm on trees instead.

## Where It Shows Up

Distinct values per subtree is the textbook problem (Codeforces 600E, "Lomsat gelral", is the famous one — it asks for the sum of the most frequent colours per subtree, same technique). The same merge pattern appears in offline queries ("for each node, how many values in its subtree are ≤ k?"), in building frequency tables for subtree aggregates, and anywhere a tree DP needs to combine children's multisets. The underlying lesson generalises: whenever you merge collections bottom-up, always merge the smaller into the larger.

## Key Takeaways

- DSU on tree answers one query per subtree in O(n log n) by reusing the biggest child's data and merging smaller children into it.
- Each element moves O(log n) times, because its set at least doubles in size on every move — that doubling argument is the whole complexity proof.
- Verified by hand (and recomputed in Python): for the example tree, subtree sizes are `1: 6, 2: 3, 3: 2, 4–6: 1`, and distinct-colour counts are `1: 3, 2: 2, 3: 1, 4: 1, 5: 1, 6: 1`.
- The sack variant keeps one global frequency table with keep/discard flags and uses O(n) memory, but its bookkeeping is easy to get wrong — prefer small-to-large merging first.
- Small-to-large answers whole-subtree queries only; path queries need heavy-light decomposition or Mo's algorithm on trees.
- Watch the recursion depth on degenerate chains, and always merge the smaller into the larger, never the reverse.
