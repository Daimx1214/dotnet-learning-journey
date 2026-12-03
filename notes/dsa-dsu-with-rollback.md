# DSU with Rollback

## What Rollback Adds to Union-Find

A disjoint set union (DSU) normally supports `union` and `find` with path compression and union by size, giving almost-constant amortised time. But path compression rewrites parent pointers in ways that cannot be undone, so a standard DSU cannot go back in time. DSU with rollback drops path compression and records every change on an operation stack, so the structure can be rewound to any earlier snapshot. The result is a *persistent* union-find: you can try a union, explore what follows from it, and then undo it exactly.

## The Design: No Path Compression, Union by Size

Two rules make rollback work:

1. **No path compression.** `find` walks parent pointers to the root without rewriting them, so `find` makes no changes at all and never needs to be recorded.
2. **Union by size.** The smaller tree is attached under the larger tree, so the tree height stays `O(log n)`. Since `find` walks up at most `O(log n)` pointers, each operation costs `O(log n)` instead of the near-constant time of a compressing DSU. That is the price of reversibility.

Every `union` that actually merges two sets pushes one record onto a stack: which root became a child, which root became the new parent, and the size of the parent before the merge. A union of two elements already in the same set pushes a marker (or nothing, as long as the count is tracked) so that rollback knows there is nothing to undo for that step.

```csharp
public sealed class RollbackDsu
{
    private readonly int[] _parent;
    private readonly int[] _size;
    // Each record: (childRoot, parentRoot, sizeOfParentBeforeMerge).
    private readonly Stack<(int Child, int Parent, int ParentSize)> _history = new();

    public RollbackDsu(int n)
    {
        _parent = new int[n];
        _size = new int[n];
        for (int i = 0; i < n; i++) { _parent[i] = i; _size[i] = 1; }
    }

    // No path compression: find is read-only, so it never needs undoing.
    public int Find(int x)
    {
        while (_parent[x] != x) x = _parent[x];
        return x;
    }

    public bool Union(int a, int b)
    {
        a = Find(a);
        b = Find(b);
        if (a == b) return false; // Already connected; nothing recorded.

        // Attach the smaller tree under the larger one.
        if (_size[a] > _size[b]) (a, b) = (b, a);
        _history.Push((a, b, _size[b]));
        _parent[a] = b;
        _size[b] += _size[a];
        return true;
    }

    public int Snapshot() => _history.Count;

    public void RollbackTo(int snapshot)
    {
        while (_history.Count > snapshot)
        {
            var (child, parent, parentSize) = _history.Pop();
            _parent[child] = child;
            _size[parent] = parentSize;
        }
    }

    public bool Connected(int a, int b) => Find(a) == Find(b);
}
```

## Rollback in Action

```text
DSU of 4 elements: {0} {1} {2} {3}
Snapshot S0 (history empty)
Union(0, 1) -> {0,1} {2} {3}; history: [(0, 1, size 1)]
Snapshot S1 (history size 1)
Union(1, 2) -> {0,1,2} {3}; history: [(0,1,1), (1,2,1)]
Connected(0, 2)? Yes.
RollbackTo(S1) -> undo Union(1,2): {0,1} {2} {3}
Connected(0, 2)? No.
RollbackTo(S0) -> undo Union(0,1): {0} {1} {2} {3}
```

Each rollback pops exactly the records pushed since the snapshot and restores the parent pointer and the size, leaving the structure byte-identical to the snapshot state.

## Use Case: Offline Dynamic Connectivity

The classic use case is offline dynamic connectivity: edges are added and removed over time, and queries ask whether two vertices are connected at a given moment. Process the timeline with a segment tree over time: insert each edge into the segment-tree nodes covering the interval during which the edge exists, then do a depth-first walk of the segment tree. At each node, union all its edges, recurse into the children to answer the queries in that time range, then roll back to the snapshot taken on entry. The DSU always reflects exactly the set of edges active at the current time point.

This works because the recursion is a depth-first traversal: every union is undone before its sibling subtree is explored. The total work is `O((m + q) log n log T)` for `m` edge-intervals, `q` queries, and `T` time points, and it solves a problem that an online DSU cannot, since a plain DSU has no deletion operation.

## Complexity

| Operation | Cost |
|-----------|------|
| `find` | `O(log n)` (height bounded by union by size) |
| `union` | `O(log n)` |
| `snapshot` | `O(1)` |
| `rollback` to a snapshot | `O(k)` for `k` unions since the snapshot, `O(1)` amortised per union undone |
| Space | `O(n)` for the arrays plus `O(number of unions)` for the history stack |

## Key Takeaways

- DSU with rollback drops path compression and records every merge on a stack, making the structure rewindable to any snapshot.
- Union by size keeps tree height at `O(log n)`, so each operation costs `O(log n)` amortised instead of the near-constant time of a compressing DSU.
- `find` makes no changes, so it never needs to be recorded; only successful merges push a history record of child, parent, and the parent's old size.
- Rollback restores parent pointers and sizes exactly, leaving the DSU identical to the snapshot state.
- The main use case is offline dynamic connectivity, where a segment tree over time pairs edge insertions with rollbacks to answer connectivity queries at any moment.
