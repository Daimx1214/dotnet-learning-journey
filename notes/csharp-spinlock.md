# SpinLock in C#

A `SpinLock` protects a critical section by busy-waiting: a thread that
finds the lock taken loops, checking again and again, instead of going
to sleep and being woken later. Sleeping costs microseconds of context
switching; spinning costs CPU — so a spin lock wins only when the wait is
shorter than a context switch.

## When spinning beats blocking

Use a spin lock when the critical section is tiny (a few instructions:
increment a counter, swap a reference, push to a small buffer), contention
is rare, and the lock is never held across anything slow. `SpinLock` is a
`struct` — deliberately, so it can be embedded in another struct with no
extra allocation — and it is the lowest-overhead lock in .NET.

Do not use it when the section does I/O, allocates heavily, calls unknown
code, or runs long: the spinning thread burns a whole core while waiting,
and on a single-core machine the holder cannot even run to release the
lock, so the spinner waits for its whole time slice. For anything longer
than a few dozen instructions, `lock` (Monitor) or `SemaphoreSlim` is the
right tool.

## Enter with lockTaken

`SpinLock` has no `try/finally`-free usage: `Enter` takes the
`lockTaken` flag by reference, and you must check it before exiting:

```csharp
private SpinLock _spinLock = new(enableThreadOwnerTracking: false);
private int _counter;

public void Increment()
{
    bool lockTaken = false;
    try
    {
        _spinLock.Enter(ref lockTaken);
        _counter++;
    }
    finally
    {
        if (lockTaken)
            _spinLock.Exit();
    }
}
```

The `lockTaken` pattern exists because `Enter` can throw (for example,
if the thread already owns the lock and owner tracking is on) — calling
`Exit` when the lock was never taken would corrupt the lock state. The
`if (lockTaken)` guard in the `finally` is mandatory, not stylistic.

For .NET 7 and later, `Enter` also has an overload that returns the
flag: `bool lockTaken = _spinLock.Enter();` — same rule applies, exit
only when the flag is true.

## Thread ownership tracking

By default, thread owner tracking is **off** (`new SpinLock(false)`):
the lock does not record which thread holds it, which makes `Enter` and
`Exit` cheaper. The trade-off is that mistakes go silently wrong — a
thread can `Exit` a lock it never took, or take the same lock twice and
deadlock with no diagnostic. Enabling tracking
(`new SpinLock(enableThreadOwnerTracking: true)`) makes the lock throw
`LockRecursionException` on re-entry by the same thread and detect a
wrong-thread `Exit`, at a small performance cost. Enable it while
developing and debugging; disable it in hot paths you have measured.

`SpinLock` is also **not re-entrant**: a thread that already holds it and
calls `Enter` again spins forever (or throws, with tracking on). And
like every thread-affinity lock, it must never be held across an `await`.

## A small benchmark-shaped example

```csharp
// Shared flag updated from many threads, section is one assignment.
private SpinLock _flagLock = new(enableThreadOwnerTracking: false);
private bool _ready;
private long _updates;

public void MarkReady()
{
    bool lockTaken = false;
    try
    {
        _flagLock.Enter(ref lockTaken);
        _ready = true;
        _updates++;
    }
    finally
    {
        if (lockTaken)
            _flagLock.Exit();
    }
}
```

Here the critical section is two assignments — far shorter than a context
switch — which is exactly the shape where spinning wins. If `MarkReady`
instead wrote to a file, this would be the wrong lock entirely.

## Key Takeaways

- `SpinLock` busy-waits instead of sleeping, so it wins only for tiny, uncontended critical sections.
- Always use the `lockTaken` flag: `Enter(ref lockTaken)`, exit only `if (lockTaken)`.
- Thread owner tracking is off by default for speed; turn it on while debugging to catch re-entry and wrong-thread exits.
- Never hold a spin lock across I/O, long work, or an `await`, and avoid it entirely on single-core machines for contended locks.
- When in doubt, use `lock` — reach for `SpinLock` only after measuring a real contention cost.
