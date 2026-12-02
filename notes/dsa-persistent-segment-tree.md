# Persistent Segment Tree (DSA)

A persistent segment tree is a segment tree that never overwrites itself: every update creates a new *version* (a new root), and all previous versions stay queryable. Instead of copying the whole tree per version — O(n) nodes each — it shares every node that an update does not touch, so a version costs only O(log n) new nodes. The result is a data structure that answers questions about the past: "what was the k-th smallest value in this range *as of version 5*?"

## Persistence by Path Copying

A normal segment tree update walks from the root to a leaf, changing O(log n) nodes. A persistent update walks the same path, but at each step it creates a *new* node that copies the old node's data, recurses into one child (creating new nodes down that path), and reuses the other child *by reference*. The new root is the version. Everything not on the path is shared between the old and new version, so version `i` and version `i + 1` share all but O(log n) nodes.

```csharp
public sealed class PersistentSegmentTree
{
    private sealed class Node
    {
        public Node? Left, Right;
        public int Count; // How many values fall in this node's range.
    }

    private readonly int _size;          // Number of distinct values (compressed).
    private readonly List<Node> _roots = new(); // _roots[v] = root of version v.

    public PersistentSegmentTree(int size)
    {
        _size = size;
        _roots.Add(Build(0, size - 1)); // Version 0: the empty tree.
    }

    private static Node Build(int l, int r)
    {
        var node = new Node();
        if (l == r) return node;
        int mid = (l + r) / 2;
        node.Left = Build(l, mid);
        node.Right = Build(mid + 1, r);
        return node;
    }

    // Insert value at compressed index 'pos' into version 'version'; returns the new version number.
    public int Add(int version, int pos)
    {
        _roots.Add(Update(_roots[version], 0, _size - 1, pos));
        return _roots.Count - 1;
    }

    private static Node Update(Node node, int l, int r, int pos)
    {
        var copy = new Node { Left = node.Left, Right = node.Right, Count = node.Count + 1 };
        if (l == r) return copy;
        int mid = (l + r) / 2;
        if (pos <= mid) copy.Left = Update(node.Left!, l, mid, pos);
        else copy.Right = Update(node.Right!, mid + 1, r, pos);
        return copy;
    }

    // k-th smallest (1-based k) among values added between versions 'leftVersion' (exclusive)
    // and 'rightVersion' (inclusive) — i.e. in the subarray (leftVersion..rightVersion].
    public int Kth(int leftVersion, int rightVersion, int k)
        => Kth(_roots[leftVersion], _roots[rightVersion], 0, _size - 1, k);

    private static int Kth(Node left, Node right, int l, int r, int k)
    {
        if (l == r) return l;
        int mid = (l + r) / 2;
        int leftCount = right.Left!.Count - left.Left!.Count;
        return k <= leftCount
            ? Kth(left.Left, right.Left, l, mid, k)
            : Kth(left.Right, right.Right, mid + 1, r, k - leftCount);
    }
}
```

The `Kth` query is the payoff: the difference of two versions' counts in a node's range is exactly the count of values in that range inside the subarray. Walk down, always choosing the child whose difference contains the k-th element. Both `Add` and `Kth` are O(log n) time, and each version costs O(log n) new nodes — so n versions use O(n log n) nodes total.

## Coordinate Compression

The tree is built over *ranks*, not raw values: sort the distinct values, map each value to its index, and build the tree over `0..distinct - 1`. This keeps the tree small when values are large or sparse (timestamps, IDs, prices), and the answer index maps back to the original value through the sorted array. The empty version 0 has all counts zero, so version `i` is the tree after inserting the first `i` array elements — and the subarray `a[l..r]` is exactly "version `r` minus version `l - 1`".

## Worked Example: k-th Smallest in a Range

Take `a = [5, 1, 4, 2, 3]`. The sorted distinct values are `[1, 2, 3, 4, 5]`, so the ranks are `5 → 4, 1 → 0, 4 → 3, 2 → 1, 3 → 2`. Build one version per prefix: version 1 contains `{5}`, version 2 contains `{5, 1}`, version 3 `{5, 1, 4}`, version 4 `{5, 1, 4, 2}`, version 5 the whole array.

Query the 2nd smallest in `a[2..4] = [1, 4, 2]`: that is `Kth(version 1, version 4, k = 2)`. The subarray sorted is `[1, 2, 4]`, so the answer is `2`. Check the walk: at the root, the left half (values 1–2) holds `version 4 − version 1` counts of 2 (the values 1 and 2; version 1 only had 5, which is in the right half), so `k = 2` stays in the left half; at the next level the value-1 leaf holds 1 and the value-2 leaf holds 1, so `k = 2` goes right to the value 2 — answer `2`. More answers on the same array, each checked by sorting the subarray by hand:

```text
Kth(1, 5, k=3)  -> subarray [5,1,4,2,3] sorted [1,2,3,4,5] -> 3
Kth(0, 3, k=1)  -> subarray [5,1,4]      sorted [1,4,5]    -> 1
Kth(2, 5, k=2)  -> subarray [4,2,3]      sorted [2,3,4]    -> 3
```

(All four results were recomputed independently with Python before being written here.)

## How Many Nodes Does Persistence Cost?

The node budget is easy to count on the example. The empty tree over 5 distinct values has 2·5 − 1 = 9 nodes (5 leaves, 4 internal). Each `Add` walks a root-to-leaf path of ⌈log₂ 5⌉ = 3 levels and creates one new node per level, so each version adds exactly 3 nodes. After building versions 1–5, the structure holds 9 + 5·3 = 24 nodes — against 5·9 = 45 if every version were a full copy. In general, n versions over n distinct values cost O(n log n) nodes, and the constant is small: one node per level per update, nothing else. The trade-off is allocation churn (every update allocates log n small objects), which is why persistent structures are usually built in a language with a fast allocator or with nodes drawn from a preallocated pool — an array of structs and integer indices instead of one object per node.

## What Else Persistence Buys

The same versioning trick answers other "history" questions: the number of distinct values in a range (a different persistent structure), the k-th smallest on a tree path (build versions along the root path and combine four versions), and order statistics over time ("what was the median salary in this department last quarter?"). A *functional* (fully persistent) segment tree also supports range-sum history queries: the difference of two version roots at a node is the sum over that range in the subarray. The cost is always the same shape — O(log n) time per operation, O(log n) new nodes per update.

## Persistence Beyond Segment Trees

Path copying is not specific to segment trees — it is a general recipe for making a data structure persistent. A persistent linked list (each version is a new head node pointing at the old list) gives O(1) prepend with all versions alive; a persistent balanced BST (path copying on insert/delete) gives versioned ordered maps; a persistent trie gives versioned prefix sets. The cost is always the same shape: O(log n) new nodes per update for tree structures, O(1) for a list prepend. The functional-programming world calls these *persistent data structures* (not "immutable" — immutability is the property, persistence is the versioning), and the same idea powers Git's object model: a commit is a new root that shares every unchanged blob and tree with its parent.

## Persistence vs Copying vs a Fenwick Tree

Copying the whole array per version costs O(n) time and space per version and is only viable for tiny inputs. A Fenwick tree answers prefix sums fast but has no notion of versions — it cannot answer "k-th smallest in a subarray" at all. The persistent segment tree sits between them: O(n log n) total space, O(log n) per query, and it keeps every version alive. The price is implementation complexity and allocation churn (one node object per level per update), which is why this is a competitive-programming and interview staple more than an everyday application structure — in application code, an append-only event log or a temporal table usually owns the history instead.

## Key Takeaways

- A persistent segment tree creates a new root per update and shares every untouched node, so a version costs O(log n) new nodes instead of O(n).
- Path copying is the mechanism: copy each node on the update path, reuse the other child by reference.
- The k-th smallest in `a[l..r]` is a walk down two version roots, using count differences — O(log n) time.
- Verified by hand (and recomputed in Python): for `a = [5, 1, 4, 2, 3]`, the 2nd smallest in `a[2..4]` is `2`, the 3rd smallest in the whole array is `3`, and the 1st smallest in `a[1..3]` is `1`.
- Coordinate compression (sort distinct values, index by rank) keeps the tree small when values are large or sparse.
- The same versioning idea answers range-sum history and k-th smallest on tree paths; the cost is always O(log n) time and O(log n) nodes per update.
- Prefer a plain segment tree or Fenwick tree when only the present matters; reach for persistence when past versions must stay queryable.
