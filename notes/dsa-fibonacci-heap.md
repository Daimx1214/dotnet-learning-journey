# Fibonacci Heap

A Fibonacci heap is a mergeable priority queue that postpones work
as long as possible: inserts and merges just splice lists together,
and the expensive tidying happens only when the minimum is
extracted. The payoff is O(1) amortized decrease-key, which is
what makes Dijkstra's and Prim's algorithms reach their best
theoretical bounds.

## Structure

The heap is a forest of heap-ordered trees whose roots sit in a
circular doubly linked list, with a pointer to the minimum root.
Trees are built by linking roots of equal degree during
consolidation: the larger root becomes a child of the smaller.
Each node stores its degree (number of children) and a mark bit
used by decrease-key.

## Amortized Bounds

| Operation     | Amortized cost |
|---------------|----------------|
| Insert        | O(1)           |
| Find-min      | O(1)           |
| Merge         | O(1)           |
| Decrease-key  | O(1)           |
| Extract-min   | O(log n)       |
| Delete        | O(log n)       |

Insert adds a one-node tree to the root list; merge concatenates
two root lists and keeps the smaller minimum pointer. Extract-min
removes the minimum root, promotes its children to the root list,
then consolidates: repeatedly link roots of equal degree until all
root degrees are distinct. Because a node of degree d has a
subtree of at least F(d+2) nodes (Fibonacci numbers — hence the
name), degrees are O(log n), so consolidation is cheap amortized
even though one extract-min can occasionally do O(n) linking.

## Decrease-Key and Cascading Cuts

Decreasing a node's key can break heap order with its parent. The
fix is to cut the node from its parent and move it to the root
list. Cutting freely would create degenerate trees, so marks
limit the damage: a node is marked when it loses its first child;
if it loses a second child, it is cut from its own parent too,
which may cascade upward. Roots are never marked.

Example: root 10 has child 20, which is marked (it already lost
one child earlier), and 20 has child 30. Decrease 30 to 5:

1. 5 < 20 breaks heap order, so cut node 5 to the root list,
   unmarked.
2. Its old parent 20 was marked and has now lost a second child,
   so cut 20 to the root list as well and clear its mark.
3. The cascade stops at root 10, which is never cut.

The roots are now 10, 20, and 5, and the minimum pointer moves to
5. The amortized analysis uses the potential function
Phi = (number of trees) + 2 * (number of marked nodes): cuts
release stored potential to pay for themselves.

```text
decreaseKey(x, newKey):
    x.key = newKey
    if x.parent exists and x.key < x.parent.key:
        cut(x); cascadingCut(x.parent)
    update min pointer
```

## Pitfalls and When to Use

- Amortized is not worst-case: a single extract-min after many
  inserts does all the deferred consolidation at once, which
  matters for latency-sensitive code.
- Constants and pointer-chasing are heavy; in practice a binary
  heap usually beats a Fibonacci heap despite worse asymptotics.
- .NET's `PriorityQueue<TElement, TPriority>` has no decrease-key
  at all, so Dijkstra implementations there typically push a new
  entry and skip stale ones when popped — often the pragmatic
  choice.
- Reach for a Fibonacci heap when decrease-key dominates and n is
  large, or when mergeable heaps with O(1) merge are required.

## Key Takeaways

- Lazy structure: insert and merge are O(1) amortized list
  splices; consolidation happens at extract-min.
- Decrease-key is O(1) amortized thanks to cuts and marks.
- Cascading cuts keep trees bushy; degree d implies subtree size
  at least F(d+2), so degrees are O(log n).
- Extract-min and delete are O(log n) amortized.
- Theoretically optimal for Dijkstra/Prim, often beaten in
  practice by binary heaps.
