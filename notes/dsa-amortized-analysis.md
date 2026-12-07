# Amortized Analysis

Some operations are usually cheap but occasionally expensive: a
dynamic array that doubles when full, a hash table that rehashes,
a stack that pops many items at once. Worst-case analysis calls
each operation O(n); **amortized analysis** says the *average*
cost over a sequence of operations is small, even though one
operation in the sequence can be expensive. The expensive ones
are rare enough that they are paid for by the cheap ones.

## Three Methods, One Idea

- **Aggregate method:** bound the total cost of `n` operations,
  then divide by `n`.
- **Accounting method:** charge each operation a little more
  than its real cost; the surplus is "credit" that pays for
  future expensive operations.
- **Potential method:** define a potential function Φ over the
  data structure; the amortized cost of an operation is its real
  cost plus the change in Φ. Expensive operations must *decrease*
  the potential.

## Worked Example: Dynamic Array Push

An array that doubles its capacity when full. Pushing `n` items
costs 1 per insertion plus the cost of copying on each resize:

- Insertions: `n` (one per push).
- Resizes at sizes 1, 2, 4, 8, ..., up to the largest power of 2
  below `n`: copying costs `1 + 2 + 4 + ... + n/2 < n`.

Total cost `< 2n`, so the amortized cost per push is **O(1)**.
Concretely, for `n = 8` pushes: insertions cost 8, resizes cost
`1 + 2 + 4 = 7` (when growing 1→2, 2→4, 4→8), total 15, average
`15 / 8 = 1.875` per push — under 2, and the average stays under
2 no matter how large `n` grows.

The accounting view: charge 2 per push — 1 for the insertion, 1
banked as credit. When a resize copies `k` elements, `k` credits
have been banked since the last resize (one per push), so the
resize is fully paid for and the balance never goes negative.

```csharp
// A minimal dynamic array, to see where the cost goes.
class DynamicArray<T>
{
    private T[] _items = new T[1];
    private int _count;

    public void Push(T value)
    {
        if (_count == _items.Length)
        {
            // O(_count) copy — the rare expensive step.
            var bigger = new T[_items.Length * 2];
            Array.Copy(_items, bigger, _count);
            _items = bigger;
        }
        _items[_count++] = value; // O(1)
    }
}
```

## Worked Example: Binary Counter Increments

Incrementing a binary counter flips a run of trailing 1s to 0 and
one 0 to 1. One increment can flip O(log n) bits, but over `n`
increments starting from 0:

- Bit 0 flips every time: `n` flips.
- Bit 1 flips every other time: `n/2` flips.
- Bit `i` flips `n / 2^i` times.

Total flips = `n + n/2 + n/4 + ... < 2n`. So the amortized cost
of an increment is **O(1)**. This is the same shape as the
dynamic array: a geometric series where the expensive steps are
exponentially rarer.

## When to Use It

- Any data structure with occasional expensive maintenance:
  dynamic arrays (`List<T>`), hash tables, splay trees, Fibonacci
  heaps, union-find with path compression.
- Arguing that a sequence of operations is fast overall, even
  when a single operation is not — the classic example is
  `List<T>.Add` in .NET, which is amortized O(1) for exactly the
  doubling reason above.
- Whenever a "worst case per operation" bound is too pessimistic
  to explain real performance.

## Trade-Offs

- Amortized bounds say nothing about a *single* operation: one
  push can still cost O(n). In latency-sensitive code (games,
  real-time systems), a worst-case spike matters more than the
  average.
- Amortized analysis assumes a sequence of operations. If you
  only ever do one operation, the bound does not apply.
- Choosing the wrong growth factor breaks the bound: growing by
  a fixed amount (say +10 each time) makes the total resize cost
  O(n²) and the amortized cost O(n). Growth must be geometric.

## Key Takeaways

- Amortized analysis bounds the average cost over a sequence,
  not the worst cost of one operation.
- Verified by hand: 8 pushes into a doubling array cost
  8 insertions + 7 copies = 15 total, average 1.875 — under 2
  per push, and the total stays below `2n` for any `n`.
- A binary counter flips fewer than `2n` bits over `n`
  increments, so an increment is amortized O(1).
- The accounting method makes it concrete: charge 2 per push,
  bank 1 credit, and resizes pay for themselves.
- One operation can still be O(n) — amortized bounds do not cap
  latency spikes.
