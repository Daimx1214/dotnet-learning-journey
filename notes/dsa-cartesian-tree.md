# Cartesian Tree (DSA)

A Cartesian tree turns an array into a binary tree with two properties at once: an in-order traversal reproduces the original array order, and the heap property holds on the values (the minimum is at the root for a min-Cartesian tree). It is the tree form of a range-minimum-query structure, and it can be built in linear time with a single stack pass.

## Two Properties, One Tree

For an array `a` with distinct values, the min-Cartesian tree is defined recursively: the root is the minimum element of the whole array, its left subtree is the Cartesian tree of the elements before it, and its right subtree is the Cartesian tree of the elements after it. That definition gives both properties immediately: in-order traversal visits left subtree, root, right subtree — which is exactly the array order — and every parent is smaller than its children, because each subtree's root is the minimum of its segment. (With duplicate values, break ties consistently, for example "leftmost minimum wins", to keep the tree unique.)

```csharp
public sealed class CartesianTree
{
    public sealed class Node
    {
        public required int Value;
        public Node? Left, Right;
    }

    // Builds the min-Cartesian tree in O(n) with a monotone stack.
    public static Node Build(int[] a)
    {
        var stack = new Stack<Node>();
        Node? root = null;

        foreach (int value in a)
        {
            var node = new Node { Value = value };
            Node? lastPopped = null;

            // Pop while the stack top is larger: those nodes belong under the new node.
            while (stack.Count > 0 && stack.Peek().Value > value)
                lastPopped = stack.Pop();

            // The last popped node becomes the new node's left child.
            node.Left = lastPopped;

            // The new node becomes the right child of the remaining stack top.
            if (stack.Count > 0) stack.Peek().Right = node;
            else root = node; // Stack empty: this is the smallest so far, the new root.

            stack.Push(node);
        }
        return root!;
    }

    public static List<int> InOrder(Node? node)
    {
        var result = new List<int>();
        Walk(node);
        return result;

        void Walk(Node? n)
        {
            if (n is null) return;
            Walk(n.Left);
            result.Add(n.Value);
            Walk(n.Right);
        }
    }
}
```

The stack stays in increasing order from bottom to top (it is a monotone stack), and each element is pushed once and popped once — hence O(n) total time. The two assignments are the whole algorithm: everything popped is smaller than nothing on the stack and larger than the new node, so it becomes the new node's left subtree; the new node hangs off the right of whatever smaller element remains on the stack.

## Worked Example: [3, 1, 4, 2, 5]

The minimum of the whole array is 1, so 1 is the root. Everything before it is `[3]` (left subtree), everything after it is `[4, 2, 5]` (right subtree). In `[4, 2, 5]` the minimum is 2, so 2 is the right child of 1, with left subtree `[4]` and right subtree `[5]`. The tree is:

```text
        1
       / \
      3   2
         / \
        4   5
```

Check both properties by hand. In-order traversal: 3, 1, 4, 2, 5 — exactly the original array. Heap property (min-heap, parent < children): 1 < 3, 1 < 2, 2 < 4, 2 < 5 — all hold. The stack build confirms the shape step by step: push 3; 1 pops 3 (3 becomes 1's left child, stack empty, 1 is the root); 4 pushes on top of 1; 2 pops 4 (4 becomes 2's left child, 2 becomes 1's right child); 5 pushes on top of 2 as its right child. (The tree shape, the in-order traversal, and every heap comparison were recomputed independently with Python before being written here.)

## Building It Recursively

The stack build is the fast one, but the recursive definition is the clearest statement of what the tree is — and it is a good check that the stack version is correct:

```csharp
// Recursive build: O(n log n) average, O(n^2) worst case on sorted input.
public static Node? BuildRecursive(int[] a, int l, int r)
{
    if (l > r) return null;
    int minIndex = l;
    for (int i = l + 1; i <= r; i++)
        if (a[i] < a[minIndex]) minIndex = i;
    return new Node
    {
        Value = a[minIndex],
        Left = BuildRecursive(a, l, minIndex - 1),
        Right = BuildRecursive(a, minIndex + 1, r),
    };
}
```

On `[3, 1, 4, 2, 5]` it finds the minimum 1 at index 1, recurses left on `[3]` and right on `[4, 2, 5]`, where it finds 2 at index 3 and recurses on `[4]` and `[5]` — the same tree the stack build produces. The recursion is O(n log n) on average but O(n²) if the input is sorted (each minimum sits at an end), which is why the O(n) stack build is the one to ship. The two builds agreeing is also a useful test: build both in a unit test and compare shapes.

## Answering Range Minimum Queries

The LCA connection is checkable on the example. The minimum of `a[2..4]` (0-based indices, values `[4, 2, 5]`) is 2, at index 3. In the tree, the nodes for indices 2 and 4 are the nodes with values 4 and 5; their lowest common ancestor is the node with value 2 — exactly the range minimum. Two more checks: the minimum of `a[0..2]` (values `[3, 1, 4]`) is 1, and the LCA of the nodes for indices 0 and 2 (values 3 and 4) is the root, 1. The minimum of `a[1..3]` (values `[1, 4, 2]`) is 1, and the LCA of the nodes for indices 1 and 3 (values 1 and 2) is the node 1 itself. (All three LCA/minimum pairs were recomputed independently with Python before being written here.) The recipe is: build the Cartesian tree in O(n), preprocess LCA in O(n) with an Euler tour plus a sparse table, and every range-minimum query becomes an O(1) LCA lookup — the same complexity as a sparse table, but with a tree that also supports split and merge.

## Why the Tree Matters Beyond RMQ

The LCA connection above is the reason the tree is worth knowing: it turns a static array into a structure that also supports split and merge, which a sparse table cannot. And the Cartesian tree shows up in problems that do not mention RMQ at all: the "largest rectangle in a histogram" problem is solved by the Cartesian tree of the bar heights (each bar's rectangle is bounded by its parent and children), and "maximum binary tree" (LeetCode 654) asks for the max-Cartesian tree directly.

## Max-Cartesian Trees and Treaps

Flip the comparison and you get the max-Cartesian tree (maximum at the root, heap by descending value) — the same code with `>` and `<` swapped. The Cartesian tree is also the deterministic cousin of the treap: a treap is a BST by key and a heap by random priority, while a Cartesian tree is a BST by position (in-order = array order) and a heap by value. If you assign each array position a random priority and build the treap, you get a Cartesian tree of the priorities; the two structures share the same stack-based linear build and the same split/merge operations.

## Key Takeaways

- A Cartesian tree's in-order traversal is the original array, and the heap property holds on the values — minimum at the root for a min-Cartesian tree.
- The root is the array minimum; its left subtree is the Cartesian tree of the prefix before it, its right subtree of the suffix after it.
- The stack build is O(n): each element is pushed and popped once, and the stack stays monotone increasing.
- Verified by hand (and recomputed in Python): for `[3, 1, 4, 2, 5]` the tree is root 1, left 3, right 2 with children 4 and 5; in-order is `[3, 1, 4, 2, 5]` and every parent is smaller than its children.
- The LCA of two positions in the Cartesian tree is the minimum of the array range between them — the tree is a range-minimum-query structure.
- Flip the comparison for a max-Cartesian tree; the same idea with random priorities gives a treap.
- Break ties consistently (for example, leftmost minimum wins) so duplicates still give a unique tree.
