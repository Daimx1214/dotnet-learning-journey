# Volatile and Memory Barriers in C#

On a multicore machine, a write made by one thread is not instantly
visible to another. The CPU may keep the value in a register or a
per-core cache, and the compiler or CPU may **reorder** reads and
writes. `volatile`, `Volatile.Read`/`Volatile.Write` and
`Thread.MemoryBarrier` are the tools that control that visibility —
they are about *ordering and visibility*, not about atomicity.

## Why a Plain bool Flag Is Not Enough

```csharp
private bool _stopRequested; // plain field

// Thread A:
_stopRequested = true;

// Thread B:
while (!_stopRequested) { /* work */ }
```

This looks correct and usually works in practice — but it is not
guaranteed. The JIT may hoist the read of `_stopRequested` out of
the loop (it can prove nothing in the loop writes it), so thread B
reads the value once, caches it in a register, and loops forever.
Even without that optimisation, a CPU core may keep serving the
stale value from its own cache indefinitely. "Usually works" is not
a correctness argument for concurrent code.

The fix is a volatile read/write, which tells the compiler and the
CPU: do not cache this, do not reorder across it.

```csharp
private volatile bool _stopRequested; // volatile keyword: same as Volatile.Read/Write

// or, explicitly:
Volatile.Write(ref _stopRequested, true);
while (!Volatile.Read(ref _stopRequested)) { /* work */ }
```

`Volatile.Read` is an **acquire** (nothing after it moves before
it) and `Volatile.Write` is a **release** (nothing before it moves
after it). Together they form a happens-before edge: everything
thread A wrote *before* the volatile write is visible to thread B
*after* its volatile read.

## Thread.MemoryBarrier

`Thread.MemoryBarrier()` is a full fence: no read or write may move
across it in either direction. It is the blunt instrument — use it
when you need to order two specific operations and `Volatile` does
not express it:

```csharp
_data = Compute();          // must be visible before _ready is set
Thread.MemoryBarrier();     // full fence
_ready = true;
```

In practice, prefer `Volatile.Write` / `Volatile.Read` (or
`Interlocked`) over a raw barrier — they say *what* ordering you
need, and the JIT emits the cheapest fence the hardware requires.

## Double-Checked Locking, Done Correctly

Lazy singleton initialisation is the classic case where volatile is
load-bearing:

```csharp
private static volatile ExpensiveService? _instance; // volatile is essential here
private static readonly object _lock = new();

public static ExpensiveService Instance
{
    get
    {
        if (_instance is null)              // fast path: no lock
        {
            lock (_lock)
            {
                if (_instance is null)      // re-check under the lock
                {
                    _instance = new ExpensiveService();
                }
            }
        }
        return _instance;
    }
}
```

Without `volatile` on `_instance`, a thread could observe a
non-null reference to a **partially constructed** object: the write
of the reference can be reordered before the writes that fill in
the object's fields. The volatile write in the assignment (and the
volatile read on the fast path) forbids that reordering. In modern
C#, `Lazy<T>` or a static constructor does this job more safely —
write double-checked locking only when you understand why the
`volatile` is there.

## Volatile vs Interlocked vs lock

| Tool | Guarantees | Use when |
| --- | --- | --- |
| `volatile` / `Volatile.Read`/`Write` | Visibility + ordering of a single read/write | A flag, a published reference |
| `Interlocked` | Atomic read-modify-write + full fence | Counters, compare-and-swap |
| `lock` | Mutual exclusion + full fence on entry/exit | Compound operations, invariants across several fields |

`volatile` does **not** make `count++` atomic: that is a read, an
increment and a write, and two threads can still lose updates. For
counters use `Interlocked.Increment(ref count)`. And `volatile`
cannot protect an invariant spanning two fields — if `_x` and `_y`
must change together, use a `lock`.

```csharp
private int _counter;
public void Increment() => Interlocked.Increment(ref _counter); // atomic, no lost updates

// Volatile alone would be wrong here:
// _counter++; // read + add + write: two threads can both read 5 and both write 6
```

## Key Takeaways

- A plain `bool` flag can be cached in a register or a core's cache,
  so another thread may never see the write — use `volatile` or
  `Volatile.Read`/`Write`.
- `Volatile.Read` is an acquire, `Volatile.Write` is a release;
  together they create a happens-before edge for all earlier writes.
- `Thread.MemoryBarrier` is a full fence in both directions — the
  blunt instrument; prefer `Volatile` or `Interlocked` where they fit.
- Double-checked locking needs the field to be `volatile`, or a
  thread can see a non-null reference to a half-constructed object.
- Volatile gives visibility, not atomicity: `count++` still needs
  `Interlocked`, and multi-field invariants still need a `lock`.
