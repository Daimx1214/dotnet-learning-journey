# The `System.Threading.Lock` Type in .NET 9

.NET 9 introduces `System.Threading.Lock`, a dedicated type for mutual exclusion, together with C# 13 support for using it in a `lock`
statement. It replaces the old habit of locking on a plain `object`.

## Why a Dedicated Type?

Locking on `object` works, but the object has no clear purpose, it is easy to lock on the wrong instance, and the runtime cannot optimize
for the pattern. A `Lock` instance says exactly what it is for, and the runtime provides a faster, lower-overhead implementation than
the general-purpose monitor used for arbitrary objects.

```csharp
public class Counter
{
    private readonly Lock _gate = new();
    private int _value;

    public void Increment()
    {
        lock (_gate)
        {
            _value++;
        }
    }

    public int Value
    {
        get
        {
            lock (_gate)
            {
                return _value;
            }
        }
    }
}
```

## How the Compiler Lowers It

When the target of a `lock` statement is a `Lock`, the C# 13 compiler does not emit `Monitor.Enter`/`Monitor.Exit`. Instead it calls
`Lock.EnterScope()`, which returns a disposable `Lock.Scope` struct, and disposes it at the end of the block, equivalent to a `using`.

```csharp
// What lock (_gate) { ... } roughly becomes:
using (_gate.EnterScope())
{
    // critical section
}
```

You can also call `EnterScope()` directly when the critical section does not fit a single block, but the `lock` statement is clearer.

## Trying to Enter Without Blocking

`Lock` offers `TryEnter()` overloads that return `false` instead of blocking, optionally with a timeout. This is useful for avoiding
deadlocks or for skipping work when another thread is already busy.

```csharp
private readonly Lock _gate = new();
private readonly List<string> _log = [];

public bool TryAdd(string entry)
{
    if (!_gate.TryEnter(TimeSpan.FromMilliseconds(50)))
        return false;

    try
    {
        _log.Add(entry);
        return true;
    }
    finally
    {
        _gate.Exit();
    }
}
```

Every successful `TryEnter` must be paired with exactly one `Exit` on the same thread.

## Checking State

`IsHeldByCurrentThread` tells whether the current thread owns the lock. It is meant for assertions and diagnostics, not for making
control-flow decisions, because the answer can change immediately.

## Pitfalls and When to Use

- Requires .NET 9 or later and C# 13 for the `lock` statement form.
- `Lock` is not reentrant across `await` points: never hold it while
  awaiting, because the continuation may run on a different thread. Use `SemaphoreSlim` for async mutual exclusion instead.
- Always declare the field `private readonly` so nothing can swap or
  lock on your gate from outside.
- Do not lock on `this`, a string, or a `Type` object; those are
  visible to other code and invite deadlocks.
- Keep critical sections short and free of I/O or callbacks.

## Key Takeaways

- `System.Threading.Lock` is the modern replacement for `object` gates.
- C# 13 lowers `lock` on a `Lock` to `EnterScope()` plus `Dispose()`.
- `TryEnter` supports non-blocking and timed acquisition.
- Pair every `TryEnter` with one `Exit` on the same thread.
- Never hold a `Lock` across an `await`; use `SemaphoreSlim` there.
