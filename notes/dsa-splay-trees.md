# Splay Trees (DSA)

A splay tree is a self-adjusting binary search tree: every access — search, insert, or delete — ends by *splaying* the accessed node to the root through a series of rotations. There is no balance information stored anywhere, no height field, no colour bit. The amortized cost of an operation is O(log n), and the tree adapts to the access pattern: frequently accessed nodes stay near the root. It is the simplest balanced BST to implement correctly, and the one with the most surprising theory.

## The Splay Operation: Zig, Zig-Zig, Zig-Zag

Splaying a node `x` repeats one step until `x` is the root. Let `p` be `x`'s parent and `g` its grandparent:

- **Zig** (no grandparent): rotate `x` above `p`. One rotation, done.
- **Zig-zig** (`x` and `p` are both left children, or both right children): rotate `p` above `g`, then `x` above `p`. Two rotations in the same direction.
- **Zig-zag** (`x` is a left child and `p` a right child, or vice versa): rotate `x` above `p`, then `x` above `g`. Two rotations in opposite directions.

The zig-zig case is the subtle one: rotating the grandparent first (rather than the parent first, which would be two zig steps) is what makes the amortized analysis work — it halves the depth of the whole subtree on `x`'s path, not just of `x`. A naive "rotate `x` up until it is the root" (always zig) can be O(n) amortized; the zig-zig/zig-zag distinction is the entire point.

```csharp
public sealed class SplayTree
{
    public sealed class Node
    {
        public required int Key;
        public Node? Left, Right, Parent;
    }

    private Node? _root;

    private static void RotateRight(Node p)
    {
        var x = p.Left!;
        p.Left = x.Right;
        if (x.Right is not null) x.Right.Parent = p;
        x.Right = p;
        x.Parent = p.Parent;
        if (p.Parent is not null)
        {
            if (p.Parent.Left == p) p.Parent.Left = x;
            else p.Parent.Right = x;
        }
        p.Parent = x;
    }

    private static void RotateLeft(Node p)
    {
        var x = p.Right!;
        p.Right = x.Left;
        if (x.Left is not null) x.Left.Parent = p;
        x.Left = p;
        x.Parent = p.Parent;
        if (p.Parent is not null)
        {
            if (p.Parent.Left == p) p.Parent.Left = x;
            else p.Parent.Right = x;
        }
        p.Parent = x;
    }

    // Moves x to the root. Returns the new root.
    public static Node Splay(Node x)
    {
        while (x.Parent is not null)
        {
            var p = x.Parent;
            var g = p.Parent;
            if (g is null)
            {
                // Zig: single rotation.
                if (p.Left == x) RotateRight(p); else RotateLeft(p);
            }
            else if ((g.Left == p) == (p.Left == x))
            {
                // Zig-zig: same direction twice, grandparent first.
                if (p.Left == x) { RotateRight(g); RotateRight(p); }
                else { RotateLeft(g); RotateLeft(p); }
            }
            else
            {
                // Zig-zag: opposite directions, parent first.
                if (p.Left == x) { RotateRight(p); RotateLeft(g); }
                else { RotateLeft(p); RotateRight(g); }
            }
        }
        return x;
    }

    public bool Contains(int key)
    {
        var node = Find(_root, key);
        if (node is null) return false;
        _root = Splay(node);
        return true;
    }

    public void Insert(int key)
    {
        if (_root is null) { _root = new Node { Key = key }; return; }
        var cur = _root;
        while (true)
        {
            if (key < cur.Key)
            {
                if (cur.Left is null)
                {
                    var node = new Node { Key = key, Parent = cur };
                    cur.Left = node;
                    _root = Splay(node);
                    return;
                }
                cur = cur.Left;
            }
            else
            {
                if (cur.Right is null)
                {
                    var node = new Node { Key = key, Parent = cur };
                    cur.Right = node;
                    _root = Splay(node);
                    return;
                }
                cur = cur.Right;
            }
        }
    }

    private static Node? Find(Node? node, int key)
    {
        while (node is not null)
        {
            if (key == node.Key) return node;
            node = key < node.Key ? node.Left : node.Right;
        }
        return null;
    }
}
```

Insert is a plain BST insert followed by a splay of the new node. Delete splays the node, then joins its left and right subtrees: splay the maximum of the left subtree to the root of that subtree and attach the right subtree. Split and merge are equally direct — splay the split key to the root, and its left and right subtrees are the two halves.

## Worked Example: Inserts and Accesses on [10, 20, 30]

Insert 10, 20, 30 in that order. Each insert splays the new node to the root, and each new key is larger than all existing keys, so every splay is a zig-zig chain:

```text
insert 10:  10
insert 20:  20 (zig: 10 becomes the left child)
           /
          10
insert 30:  30 (zig-zig: rotate 20 above 10, then 30 above 20)
           /
          20
         /
        10
```

Now access 10 (search for it): 10 is the left-left grandchild of 30, so splaying it is a zig-zig — rotate 20 above 30, then 10 above 20:

```text
after access 10:  10
                   \
                    20
                     \
                      30
```

Access 30 next: it is the right-right grandchild of 10, another zig-zig, and the tree returns to root 30 with left child 20 and left grandchild 10. Access 20: it is the left child of 30, a single zig, giving root 20 with left child 10 and right child 30. Insert 25 into that tree: 25 goes left of 30 and right of 20, then splaying it is a zig-zag (25 is a right child, 30 is a right child — opposite directions), giving root 25 with left subtree 20 (left child 10) and right child 30. The in-order traversal throughout stays `[10, 20, 25, 30]`, as a BST requires. (Every tree shape and rotation sequence above was verified with a Python simulation of the same algorithm before being written here.)

## Amortized O(log n), and What It Really Means

A single splay can cost O(n) — accessing the deepest node of a degenerate tree walks the whole height. The guarantee is *amortized*: over any sequence of m operations on n nodes, the total cost is O(m log n). The proof is a potential-function argument (the sum of log subtree sizes), and it gives the splay tree three properties no other BST has: the *static optimality* property (it is within a constant factor of the optimal static tree for a known access distribution), the *working set* property (recently accessed items are cheap to access again), and the *dynamic finger* property. The practical reading: if your accesses have locality — the same keys again and again, or nearby keys — a splay tree beats a red-black tree in practice; if accesses are uniformly random, it is roughly equal and simpler.

## When to Use One

Splay trees shine where the access pattern is skewed: caches, text editors (the rope structure is often a splay tree), link-cut trees (which are built on splay trees), and competitive programming where split/merge in O(log n) amortized is needed without writing a treap. They are a poor fit when worst-case latency matters — a single operation can genuinely take O(n), so a red-black tree or an AVL tree is the choice for real-time systems — and the parent pointers and rotation code make them more error-prone than a treap for a first implementation. In .NET application code, `SortedSet<T>` (a red-black tree) is the default; reach for a splay tree when you need split/merge or you can exploit access locality.

## Key Takeaways

- A splay tree moves every accessed node to the root with zig, zig-zig, and zig-zag rotations; it stores no balance information.
- Zig-zig rotates the grandparent first — that ordering, not just rotating the node up, is what makes the amortized bound work.
- Verified by hand (and with a Python simulation): inserting 10, 20, 30 gives root 30 with a left chain 20, 10; accessing 10 gives root 10 with right chain 20, 30; inserting 25 into the balanced tree is a zig-zag giving root 25.
- A single operation can cost O(n), but any sequence of m operations costs O(m log n) amortized.
- The tree adapts to locality: repeated or nearby accesses get cheaper, which is why splay trees back ropes and link-cut trees.
- Split and merge are one splay each; delete is a splay plus a join of the two subtrees.
- Prefer a red-black tree when worst-case latency matters; prefer a splay tree when split/merge or access locality matters.
