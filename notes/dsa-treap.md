# Treap — a Randomized Binary Search Tree

A treap is a binary search tree that is also a heap: every node has a
**key** (BST order) and a **priority** (heap order). Keys are ordered
left-to-right like a normal BST; priorities are random, so the tree
stays balanced *in expectation* without any rotation cases to memorize.
The expected height is O(log n), and every operation below is
O(log n) expected time.

## The Core Idea

Give every key a random priority when it is inserted. Keep the BST
property on keys and the max-heap property on priorities (parent
priority > child priority). Because the priorities are random, the
shape of the tree is the same as if the keys had been inserted in
random order — and random insertion order gives a balanced tree.

The two building blocks are **split** and **merge**:

- `Split(root, key)` returns `(L, R)` where `L` holds keys `< key`
  and `R` holds keys `>= key`.
- `Merge(L, R)` joins two treaps where every key in `L` is smaller
  than every key in `R`.

```csharp
sealed class TreapNode
{
    public int Key;
    public int Priority; // Random heap key, fixed at insertion.
    public TreapNode? Left, Right;
    public int Size;     // Subtree size, for order statistics.

    public TreapNode(int key, int priority)
    {
        Key = key;
        Priority = priority;
        Size = 1;
    }
}

static void Update(TreapNode node) =>
    node.Size = 1 + Size(node.Left) + Size(node.Right);

static int Size(TreapNode? node) => node?.Size ?? 0;

// Split by key: left gets keys < key, right gets keys >= key.
static (TreapNode? left, TreapNode? right) Split(TreapNode? root, int key)
{
    if (root is null) return (null, null);

    if (key <= root.Key)
    {
        var (l, r) = Split(root.Left, key);
        root.Left = r;
        Update(root);
        return (l, root);
    }

    var (l2, r2) = Split(root.Right, key);
    root.Right = l2;
    Update(root);
    return (root, r2);
}

static TreapNode? Merge(TreapNode? left, TreapNode? right)
{
    if (left is null) return right;
    if (right is null) return left;

    if (left.Priority > right.Priority)
    {
        left.Right = Merge(left.Right, right);
        Update(left);
        return left;
    }

    right.Left = Merge(left, right.Left);
    Update(right);
    return right;
}
```

## Everything Else Is Split + Merge

Once split and merge exist, the rest of the API is one-liners:

```csharp
// Insert: split at the key, merge left + new node + right.
static TreapNode? Insert(TreapNode? root, TreapNode node)
{
    var (l, r) = Split(root, node.Key);
    return Merge(Merge(l, node), r);
}

// Delete: split out the key, then merge the two remaining parts.
static TreapNode? Delete(TreapNode? root, int key)
{
    var (l, mid) = Split(root, key);
    var (_, r) = Split(mid, key + 1); // mid holds exactly the key
    return Merge(l, r);
}

// Search: plain BST walk, priorities do not matter.
static bool Contains(TreapNode? root, int key)
{
    while (root is not null)
    {
        if (key == root.Key) return true;
        root = key < root.Key ? root.Left : root.Right;
    }
    return false;
}
```

## Order Statistics for Free

Because each node stores its subtree size, the kth smallest element
is a walk down the tree: go left if `k` is inside the left subtree,
take the node if `k` equals `left.Size + 1`, otherwise go right with
`k - left.Size - 1`. That is O(log n) expected, the same idea as a
Fenwick tree but on a dynamic ordered set.

## Implicit Treap: Sequences Instead of Keys

Drop the keys and use the *position* as the implicit key: split by
index instead of by key value. An implicit treap is a balanced
sequence that supports insert/delete at any position, range reverse
(with a lazy flag) and range aggregates in O(log n) — the classic
tool for problems like "reverse a substring" or "move a segment",
where a plain list would be O(n) per operation.

## When to Use a Treap

- An ordered set with split/merge operations (range delete, split a
  set into two at a key) — an AVL or red-black tree cannot split and
  merge this cleanly.
- Order statistics on a changing set (kth element, rank of a key).
- Implicit treaps for sequence problems with range operations.
- Competitive programming, where the code is short and there are no
  rotation cases to get wrong.

## Trade-Offs

- Balance is only *expected*: a bad random seed can, in theory,
  produce a degenerate tree. In practice the probability is
  negligible, and reseeding fixes it.
- Extra memory per node for the priority and subtree size.
- Not cache-friendly: nodes are heap-allocated and scattered, unlike
  a sorted array. For a mostly static set, a sorted array with binary
  search is faster; a treap wins when the set changes often.
- .NET has no built-in treap — `SortedSet<T>` is a red-black tree
  and cannot split/merge. A treap is one of the few balanced trees
  worth hand-rolling when the problem needs its operations.

## Key Takeaways

- Split and merge are the only primitives a treap needs — insert,
  delete, search and order statistics are all built on them.
- Random priorities make the tree balanced in expectation, so every
  operation is O(log n) expected with no rotation cases to memorize.
- Subtree sizes turn a treap into an order-statistics tree: kth
  element and rank are O(log n) walks.
- An implicit treap (split by index, not by key) is a balanced
  sequence with O(log n) insert, delete, reverse and range queries.
- .NET has no built-in treap — hand-roll one when the problem needs
  split/merge or order statistics on a changing set.
