# Skew Heap

A skew heap is a self-adjusting mergeable heap: a binary tree with
heap order and no balance information at all — no heights, no
ranks, no colours. Every operation is built from one merge
procedure that swaps children along the way, and that swapping is
enough to guarantee O(log n) amortized time.

## The Merge Operation

To merge two skew heaps, take the smaller root, recursively merge
its right subtree with the other heap, then swap its left and
right children:

```csharp
Node? Merge(Node? a, Node? b)
{
    if (a is null) return b;
    if (b is null) return a;
    if (a.Key > b.Key) (a, b) = (b, a);   // a has the smaller root

    a.Right = Merge(a.Right, b);
    (a.Left, a.Right) = (a.Right, a.Left); // the self-adjusting swap
    return a;
}
```

Insert is `Merge(heap, new Node(key))`, find-min reads the root,
and delete-min is `Merge(root.Left, root.Right)`. The unconditional
swap is the whole trick: the right spine that merge just walked
becomes the left spine, so the next merge down that side is short.
Unlike a leftist heap, nothing is stored to decide when to swap —
it always swaps.

## Worked Merge Trace

Merge heap A (root 3, left 7, right 10) with heap B (root 5, left
6, right 12):

1. `Merge(3, 5)`: 3 is smaller, so merge 3's right child with B:
   `Merge(10, 5)`.
2. `Merge(10, 5)`: 5 is smaller, so merge 5's right child with
   the 10 heap: `Merge(12, 10)`.
3. `Merge(12, 10)`: 10 is smaller; merge its right child (null)
   with 12, giving 12. Swap 10's children: left becomes 12, right
   becomes null. Return the 10 tree.
4. Back in step 2, 5's right child is now the 10 tree. Swap 5's
   children: left becomes 10 (with left child 12), right becomes
   6. Return the 5 tree.
5. Back in step 1, 3's right child is the 5 tree. Swap 3's
   children: left becomes the 5 tree, right becomes 7.

```text
      3
     / \
    5   7
   / \
 10   6
 /
12
```

All six keys are present, heap order holds on every edge
(3 < 5 < 10 < 12, 5 < 6, 3 < 7), and the long right spine the
merge descended has been flipped to the left.

## Complexity

Merge, insert, and delete-min are O(log n) amortized; find-min is
O(1). A single merge can still cost O(n) in the worst case — for
example merging two degenerate right-leaning chains — but the
swaps ensure such an expensive merge leaves the tree in a state
where subsequent merges are cheap, which is what the amortized
analysis formalises. There is no worst-case logarithmic guarantee
per operation, unlike a leftist or binomial heap.

## Pitfalls and When to Use

- Do not skip the swap when it "looks unnecessary"; it is the only
  balancing mechanism the structure has.
- The recursion depth equals the right-spine length, which can be
  O(n) for one merge — a stack-overflow risk on adversarial input
  in recursive implementations.
- Because merge only rewrites nodes on the merge path, a
  functional (persistent) version that copies those nodes is easy
  and shares the rest of the tree between versions.
- Choose a skew heap when you need a mergeable heap with minimal
  code and amortized bounds are acceptable; choose a leftist or
  binomial heap when worst-case guarantees matter.

## Key Takeaways

- A skew heap is a heap-ordered binary tree with no balance data.
- Merge recurses down right spines and swaps children at every
  step on the way back.
- Insert and delete-min are both expressed through merge.
- Operations are O(log n) amortized, O(n) worst case for one
  merge.
- Simplicity is the selling point: about ten lines of code.
