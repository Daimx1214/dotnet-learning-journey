# Custom Awaitables in C#

`await` does not require a `Task`. The compiler only needs the awaited
expression to follow the *awaitable pattern*: it must expose a `GetAwaiter()`
method, and the returned awaiter must implement `System.Runtime.CompilerServices.INotifyCompletion`
(or `ICriticalNotifyCompletion`), with `IsCompleted`, `OnCompleted(Action)`,
and `GetResult()`. `Task` and `Task<T>` are just the built-in awaitables —
you can write your own.

It matters because some operations are not tasks at all: a timer that fires
once, a lock that becomes free, a value that is already computed, or a
synchronization primitive from another library. A custom awaitable lets
callers `await` those things with the same syntax as any other async work,
instead of wrapping everything in `TaskCompletionSource<T>` and paying for
a `Task` allocation every time.

## The Awaitable Pattern

The pattern has three parts. The awaitable exposes `GetAwaiter()`; the
awaiter reports completion and wires up the continuation; `GetResult()`
delivers the value (or throws the stored exception).

```csharp
using System.Runtime.CompilerServices;

// A minimal awaitable that is already complete.
public readonly struct CompletedAwaitable
{
    public CompletedAwaiter GetAwaiter() => new();
}

public readonly struct CompletedAwaiter : INotifyCompletion
{
    public bool IsCompleted => true;               // already done: no suspension
    public void OnCompleted(Action continuation) { } // never called when complete
    public void GetResult() { }                    // nothing to return
}

// Usage:
await new CompletedAwaitable(); // returns immediately, no Task allocated
```

When `IsCompleted` is `true`, the compiler never suspends the method — the
continuation runs inline. That is the whole performance point: a custom
awaitable that usually completes synchronously avoids the `Task` object and
the state-machine hop entirely.

## A Real Example: Awaiting a Delay Without a Task

`Task.Delay` allocates a `Task` and a timer. A hand-rolled awaitable can
wrap `System.Threading.Timer` directly and complete the awaiting method
through the awaiter's `OnCompleted` path:

```csharp
using System.Runtime.CompilerServices;

public sealed class DelayAwaitable : INotifyCompletion
{
    private readonly int _milliseconds;
    private Action? _continuation;

    public DelayAwaitable(int milliseconds) => _milliseconds = milliseconds;

    public DelayAwaitable GetAwaiter() => this;

    public bool IsCompleted => false;

    public void OnCompleted(Action continuation)
    {
        _continuation = continuation;
        // Fire once, then run the continuation on a thread-pool thread.
        _ = new Timer(_ => _continuation?.Invoke(),
                      null, _milliseconds, Timeout.Infinite);
    }

    public void GetResult() { }
}

// Usage:
await new DelayAwaitable(250);
Console.WriteLine("250 ms later, no Task was ever created.");
```

This is a teaching example, not a recommendation to replace `Task.Delay` —
the built-in version handles cancellation, re-use, and disposal. The point
is the shape: the awaiter *is* the awaitable here, `IsCompleted` is false
until the timer fires, and `OnCompleted` stores the continuation the
compiler hands over.

## INotifyCompletion vs ICriticalNotifyCompletion

There are two awaiter interfaces, and the difference is one method:

- `INotifyCompletion` has `OnCompleted(Action)`. The runtime captures the
  current `ExecutionContext` (async locals, culture, security context) and
  restores it when the continuation runs. That is the safe default.
- `ICriticalNotifyCompletion` adds `UnsafeOnCompleted(Action)`, which skips
  the `ExecutionContext` capture. It is faster, but `AsyncLocal<T>` values
  and other context will *not* flow to the continuation.

`Task`'s awaiter implements the critical interface internally and the
compiler picks `UnsafeOnCompleted` when it can. Your own awaiter should
implement plain `INotifyCompletion` unless you have measured the context
flow as a real cost and you are sure nothing downstream depends on it.

```csharp
// Prefer this unless you have a measured reason not to.
public struct SafeAwaiter : INotifyCompletion
{
    public bool IsCompleted => true;
    public void OnCompleted(Action continuation) => continuation();
    public void GetResult() { }
}
```

## Awaiting a Value That Is Already There

The most common legitimate custom awaitable is one that usually has its
result ready — a cache, a pre-computed value, or a fast path. `ValueTask<T>`
already covers this case for most code, but the pattern shows why it works:

```csharp
public readonly struct MaybeCached<T>
{
    private readonly T? _value;
    private readonly Task<T>? _loader;

    public MaybeCached(T value) => (_value, _loader) = (value, null);
    public MaybeCached(Task<T> loader) => (_value, _loader) = (default, loader);

    public Awaiter GetAwaiter() => new(this);

    public readonly struct Awaiter : INotifyCompletion
    {
        private readonly MaybeCached<T> _parent;
        public Awaiter(MaybeCached<T> parent) => _parent = parent;

        public bool IsCompleted => _parent._loader is null
                                || _parent._loader.IsCompleted;

        public void OnCompleted(Action continuation)
            => _parent._loader!.GetAwaiter().OnCompleted(continuation);

        public T GetResult() => _parent._loader is null
            ? _parent._value!
            : _parent._loader.GetAwaiter().GetResult();
    }
}
```

On a cache hit, `IsCompleted` is true and the method never suspends — no
`Task` allocation, no context switch. On a miss it delegates to the real
task's awaiter. This is exactly the optimisation `ValueTask<T>` performs;
write it yourself only when `ValueTask<T>` cannot express the shape.

## When to Write One — and When Not To

Write a custom awaitable when:

1. **The operation is not naturally a `Task`.** A lock, a timer, a
   one-shot event, or a foreign async primitive (for example a JavaScript
   promise bridged into .NET, or a `ManualResetValueTaskSourceCore<T>`
   backed pool).
2. **The synchronous fast path dominates.** The awaitable completes
   immediately in the common case and the `Task` allocation shows up in a
   profiler — the same rule as for `ValueTask<T>`.
3. **You need `await` syntax over a non-Task API** so callers do not have
   to learn a second pattern (for example `await myLock.LockAsync()`).

Do **not** write one when:

- `Task<T>` or `ValueTask<T>` already fits. They handle cancellation,
  exceptions, multiple awaiters, `ConfigureAwait`, and `WhenAll` for free.
- You need combinators: `Task.WhenAll`, `Task.WhenAny`, `Task.Delay`, and
  `CancellationToken` integration all assume `Task`. A custom awaitable
  composes with none of them unless you wrap it back into a `Task`.
- More than one consumer awaits the same operation. A hand-rolled awaiter
  typically supports a single continuation; `Task` supports any number.

The decision rule is simple: reach for `Task` first, `ValueTask<T>` when
the fast path is hot, and a custom awaitable only when the operation
itself is not a task.

## Common Pitfalls

- **Forgetting `GetResult` must throw.** If the operation failed, the
  exception must surface from `GetResult()`, not from `OnCompleted`. The
  compiler rethrows whatever `GetResult()` throws at the `await` point.
- **Calling the continuation more than once** (or never). Store it, call
  it exactly once, then drop the reference — a leaked continuation keeps
  the whole async state machine alive.
- **Mutating a struct awaiter after `OnCompleted`.** Awaiters are often
  structs; the compiler copies them. Keep all mutable state in a
  reference-type box or in the awaitable itself, never in a field the
  compiler might have copied.
- **Swallowing `ExecutionContext`.** Implementing `ICriticalNotifyCompletion`
  without understanding it silently breaks `AsyncLocal<T>` flow — the
  classic symptom is a correlation ID that vanishes after the first await.

## Key Takeaways

- `await` needs only the pattern — `GetAwaiter()`, `IsCompleted`,
  `OnCompleted(Action)`, `GetResult()` — not a `Task`.
- `INotifyCompletion` flows `ExecutionContext`; `ICriticalNotifyCompletion`
  skips it for speed and is only safe when nothing downstream needs that
  context.
- A custom awaitable pays off when the operation is not naturally a task,
  or when the synchronous fast path dominates and the `Task` allocation is
  measured, not guessed.
- `GetResult()` is where exceptions surface; the continuation must be
  invoked exactly once and then released.
- Prefer `Task` first and `ValueTask<T>` second — a custom awaitable gives
  up `WhenAll`, `WhenAny`, cancellation, and multiple awaiters, so it must
  earn its place.
