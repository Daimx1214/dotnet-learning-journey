# Lock-Free Programming in C#

Lock-free programming coordinates threads with atomic operations instead of
locks, so a thread that is paused or preempted cannot block everyone else.
In C# the building blocks are `Interlocked` operations and `Volatile`
reads/writes. It is powerful, subtle, and usually unnecessary — but
understanding it explains how `ConcurrentQueue`, counters, and lazy
initialisation work under the hood.

## The CAS Loop

The core primitive is compare-and-swap: `Interlocked.CompareExchange`
atomically replaces a value only if it still equals an expected value, and
returns the original. The standard pattern retries until it wins:

```csharp
private int _counter;

public int IncrementBy(int amount)
{
    int current = Volatile.Read(ref _counter);
    while (true)
    {
        int updated = current + amount;
        int seen = Interlocked.CompareExchange(ref _counter, updated, current);
        if (seen == current)
            return updated;      // we won the race
        current = seen;          // someone else changed it; retry
    }
}
```

(For a plain increment, `Interlocked.Add` does this in one instruction.)
`Volatile.Read`/`Write` prevent caching/reordering that would break the
algorithm; `Interlocked` operations also act as full memory fences.

## A Lock-Free Stack Sketch

The classic Treiber stack pushes by CAS-ing the head pointer:

```csharp
private sealed class Node { public int Value; public Node? Next; }
private Node? _head;

public void Push(int value)
{
    var node = new Node { Value = value };
    while (true)
    {
        Node? head = Volatile.Read(ref _head);
        node.Next = head;
        if (Interlocked.CompareExchange(ref _head, node, head) == head)
            return;
    }
}

public bool TryPop(out int value)
{
    while (true)
    {
        Node? head = Volatile.Read(ref _head);
        if (head is null) { value = 0; return false; }
        if (Interlocked.CompareExchange(ref _head, head.Next, head) == head)
        {
            value = head.Value;
            return true;
        }
    }
}
```

Each retry means another thread progressed, so the system moves forward.

## The ABA Problem

CAS only checks that a value *looks* the same, not that it never changed.
If the head goes A → B → A (A popped, then the same node object pushed
again), a thread holding the old A succeeds with its CAS even though the
stack's contents changed underneath it — potentially corrupting the list.
In garbage-collected C# this is less deadly than in C++ (no freed memory is
reused under you), but reusing pooled node objects can still trigger it.
Mitigations include version-stamped pointers or simply allocating a fresh
node per push, as above.

## Progress Guarantees

- **Obstruction-free:** a thread finishes if it runs alone long enough;
  contention may force retries.
- **Lock-free:** at least one thread always completes in finite steps —
  the CAS loops above qualify.
- **Wait-free:** every thread completes in a bounded number of its own
  steps. Strongest guarantee, hardest to achieve.

## When Locks Are Simpler

A plain `lock` is easier to get right, composes across multiple fields,
and is fast when contention is low. Reach for lock-free code only for
proven hot spots, prefer `System.Collections.Concurrent` types over
hand-rolled versions, and test under real contention.

## Key Takeaways

- `Interlocked.CompareExchange` plus a retry loop is the foundation; use
  `Volatile` for the reads feeding it.
- Lock-free means the system always progresses, even if one thread retries.
- ABA: CAS cannot tell "unchanged" from "changed and changed back" —
  fresh allocations avoid most of it in C#.
- Wait-free > lock-free > obstruction-free in guarantee strength and
  implementation difficulty.
- Default to `lock` and concurrent collections; hand-roll lock-free code
  only with measurements and stress tests.
