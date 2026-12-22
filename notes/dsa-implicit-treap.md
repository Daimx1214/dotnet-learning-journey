# Implicit Treaps: A Balanced Sequence Structure

A treap is a binary search tree by key and a heap by a random priority assigned to each node,
which keeps it balanced with high probability without rebalancing bookkeeping. An implicit treap
drops the explicit key entirely: a node's key is its index in the sequence, defined by the size of
its left subtree, and the inorder traversal is the sequence itself. This turns a treap into a
balanced list supporting insert, delete, split, merge, and range operations — including reversing
a whole range — in expected O(log n) time.

## Split and merge: the only two operations

Everything is built from two primitives:

- `Split(root, k)` divides the sequence into the first k elements and the rest.
  Compare k with the left subtree size: if the cut falls in the left subtree,
  recurse there and reattach; otherwise recurse right with k reduced.
- `Merge(a, b)` joins two sequences where every element of `a` precedes every
  element of `b`. The root with the smaller priority (higher heap position) wins;
  the other tree merges into the appropriate side.

Each node stores its subtree size, updated after every split and merge step: `size = 1 +
size(left) + size(right)`. Insert at position i is `Merge(Merge(left, newNode), right)` after
`Split(root, i)`. Delete is split, split again to isolate one element, then merge the outer parts.
A range operation on [l, r] splits out the middle tree, applies the operation to its root, and
merges everything back. Range reverse is the classic trick: set a lazy `reversed` flag on the
middle root and swap children only when the flag is pushed during a later operation, making the
reversal itself O(log n) for the splits.

## Worked example

Take the sequence [10, 20, 30, 40, 50] with random priorities [5, 2, 8, 1, 6] (smaller wins). The
smallest priority is 1 at value 40, so 40 is the root. Its left subtree holds [10, 20, 30], rooted
at 20 (priority 2) with children 10 and 30; its right child is 50. Inorder traversal gives back
10, 20, 30, 40, 50, and the root's subtree size is 5, with 20's subtree size 3.

Now some operations, each just splits and merges:

- Split at k = 2: left = [10, 20], right = [30, 40, 50].
- Reverse the range at indices 1..3 of the original: split into [10],
  [20, 30, 40], [50], flip the middle's lazy flag, merge back to get
  [10, 40, 30, 20, 50].
- Insert 25 at index 2 of the original: split at 2, merge [10, 20], [25], and
  [30, 40, 50] to get [10, 20, 25, 30, 40, 50].
- Delete index 0 of that: split off [10], merge the rest:
  [20, 25, 30, 40, 50].

No element ever shifts position in an array; only O(log n) pointers change.

## C# sketch

```csharp
class Node
{
    public int Value, Priority, Size = 1;
    public bool Reversed;
    public Node? Left, Right;
    public Node(int value, int priority) { Value = value; Priority = priority; }
}

static int Size(Node? t) => t?.Size ?? 0;

static void Push(Node? t)
{
    if (t is not { Reversed: true }) return;
    t.Reversed = false;
    (t.Left, t.Right) = (t.Right, t.Left);
    if (t.Left != null) t.Left.Reversed ^= true;
    if (t.Right != null) t.Right.Reversed ^= true;
}

static void Update(Node t) => t.Size = 1 + Size(t.Left) + Size(t.Right);

// First k elements go to l, the rest to r.
static void Split(Node? t, int k, out Node? l, out Node? r)
{
    if (t == null) { l = r = null; return; }
    Push(t);
    if (Size(t.Left) >= k)
    {
        Split(t.Left, k, out l, out t.Left); r = t; Update(r);
    }
    else
    {
        Split(t.Right, k - Size(t.Left) - 1, out t.Right, out r); l = t; Update(l);
    }
}

static Node? Merge(Node? a, Node? b)
{
    if (a == null) return b;
    if (b == null) return a;
    if (a.Priority < b.Priority)
    {
        Push(a); a.Right = Merge(a.Right, b); Update(a); return a;
    }
    Push(b); b.Left = Merge(a, b.Left); Update(b); return b;
}
```

## Complexity and pitfalls

Split and merge each follow one root-to-leaf path, so expected O(log n) time and O(n) memory. The
pitfalls are discipline issues: forgetting `Push` before reading children (a pending reversal
makes left and right lie), forgetting `Update` after reattaching a child (sizes, and therefore
every index, go wrong), and weak random priorities — sequential or correlated priorities can
degenerate the tree toward a list. Recursion depth is expected-logarithmic but unbounded in
theory, so very large inputs may want an explicit stack or a depth guard.

## Key Takeaways

- An implicit treap keys nodes by position: index = left subtree size.
- Split and merge are the only primitives; insert, delete, and range ops compose
  from them.
- Lazy flags make range reverse (and similar range updates) O(log n).
- Always Push before descending and Update after reattaching.
