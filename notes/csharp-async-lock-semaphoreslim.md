# Async Locking With SemaphoreSlim

`lock` and `await` do not mix. A `lock` block must be entered and exited
on the same thread, synchronously — but `await` can resume the method on
a different thread, and while the method is suspended the lock is still
held, blocking everyone else. The result is deadlocks, or a compile error
if you try to `await` inside the block at all:

```csharp
private readonly object _sync = new();

// DOES NOT COMPILE: cannot await inside a lock block.
lock (_sync)
{
    await LoadAsync(); // error CS1996: cannot await in the body of a lock
}
```

`SemaphoreSlim` is the async-compatible replacement: `WaitAsync()` returns
a `Task` that completes when the semaphore is acquired, so the method can
suspend while waiting instead of blocking a thread.

## The SemaphoreSlim(1, 1) Pattern

A semaphore created with an initial count of 1 and a maximum count of 1
behaves exactly like a lock — one holder at a time — but it works across
`await`:

```csharp
private readonly SemaphoreSlim _gate = new(1, 1);

public async Task<string> GetOrLoadAsync(string key)
{
    await _gate.WaitAsync(); // suspends instead of blocking a thread
    try
    {
        if (_cache.TryGetValue(key, out var value))
            return value;

        value = await LoadFromDatabaseAsync(key); // await INSIDE the lock: fine
        _cache[key] = value;
        return value;
    }
    finally
    {
        _gate.Release(); // always release, even on exception
    }
}
```

The `try`/`finally` is not optional. If the body throws and the semaphore
is never released, every later caller waits forever — a permanent deadlock
that no timeout will fix. `WaitAsync` itself can also take a
`CancellationToken` or a timeout:

```csharp
// Give up after 5 seconds instead of waiting forever.
bool acquired = await _gate.WaitAsync(TimeSpan.FromSeconds(5));
if (!acquired)
    throw new TimeoutException("Could not acquire the lock in 5 seconds.");
try { /* ... */ }
finally { _gate.Release(); }
```

## Why lock{} Fails With await — In Detail

Three separate reasons, each sufficient on its own:

1. **The compiler forbids it.** `await` inside a `lock` block is a
   compile error (CS1996). The language designers chose to make the
   mistake impossible rather than merely dangerous.
2. **Thread affinity.** `Monitor` (which `lock` uses) records the owning
   thread. After an `await`, the continuation may run on a different
   thread-pool thread, and `Monitor.Exit` from a thread that does not own
   the lock throws `SynchronizationLockException`.
3. **Blocking while suspended.** Even if the compiler allowed it, the
   lock would be held for the whole duration of the awaited I/O — a
   database call holding a lock for 200 ms serialises every other caller
   for 200 ms, for no reason. `SemaphoreSlim.WaitAsync` releases the
   thread while waiting, so the thread pool stays free to do other work.

The same reasoning applies to `Mutex` and `ReaderWriterLockSlim` — both
are thread-affine and cannot cross an `await`. `SemaphoreSlim` is the
only built-in primitive designed for async code.

## Limiting Concurrency, Not Just Mutual Exclusion

A semaphore with a count above 1 limits *how many* can enter, rather
than allowing only one. This is the standard throttle for a scarce
resource:

```csharp
// At most 5 concurrent calls to the external API.
private readonly SemaphoreSlim _apiThrottle = new(5, 5);

public async Task<string> CallApiAsync(string url, CancellationToken ct)
{
    await _apiThrottle.WaitAsync(ct);
    try
    {
        return await _http.GetStringAsync(url, ct);
    }
    finally
    {
        _apiThrottle.Release();
    }
}
```

With 100 callers and a limit of 5, the work proceeds in ⌈100 / 5⌉ = 20
waves — 5 run while 95 wait, then the next 5, and so on. The arithmetic
is the same shape as `Parallel.ForEachAsync` with `MaxDegreeOfParallelism`
5, but the semaphore works anywhere: inside a loop, across methods, or
shared between unrelated call sites.

## Disposal and Lifetime

`SemaphoreSlim` implements `IDisposable` because it may allocate a
`WaitHandle` lazily (only if `AvailableWaitHandle` is accessed or a
synchronous `Wait` is used). In practice:

- **Do not dispose a semaphore that is still in use.** Disposing while
  callers are waiting throws `ObjectDisposedException` in the waiters.
- **A long-lived semaphore (a field on a service) does not need
  disposing** — its lifetime is the application's lifetime, and the
  finalizer handles the handle. Disposing it in the service's `Dispose`
  is correct but optional.
- **A short-lived semaphore created per operation should be disposed**,
  typically with `using`, once all waiters have finished.

```csharp
// Short-lived: created, used, disposed in one method.
using var gate = new SemaphoreSlim(1, 1);
await gate.WaitAsync();
try { await WorkAsync(); }
finally { gate.Release(); }
```

One subtle trap: **never dispose a `SemaphoreSlim` while another thread
is inside `WaitAsync`**. The wait completes with an
`ObjectDisposedException`, which is usually not what the caller expected.
Dispose only after you can prove no one is waiting — for a shared field,
that means at application shutdown.

## Common Mistakes

```csharp
// MISTAKE 1: Wait() blocks a thread — defeats the purpose.
_gate.Wait();          // blocks the thread-pool thread
await WorkAsync();

// MISTAKE 2: forgetting Release in a finally — one exception
// permanently locks everyone else out.
await _gate.WaitAsync();
await WorkAsync();     // throws -> semaphore never released
_gate.Release();

// MISTAKE 3: releasing more times than acquired.
// Each Release() increments the count; an extra Release() lets two
// callers in at once, silently breaking mutual exclusion.
_gate.Release();
_gate.Release();       // count is now 2 — the "lock" allows 2 holders

// MISTAKE 4: creating a new semaphore per call — every caller gets
// its own lock, so nothing is actually synchronized.
public async Task WorkAsync()
{
    var gate = new SemaphoreSlim(1, 1); // fresh lock, protects nothing
    await gate.WaitAsync();
    try { /* ... */ } finally { gate.Release(); }
}
```

Mistake 4 is the most common in real code: the semaphore must be a
shared field (or a shared static), not a local. A lock that nobody else
can see is not a lock.

## SemaphoreSlim vs lock: A Decision Table

| Situation | Use |
|---|---|
| Synchronous code, short critical section | `lock` — simpler, faster |
| Any `await` inside the critical section | `SemaphoreSlim(1, 1)` |
| Limiting concurrency to N > 1 | `SemaphoreSlim(N, N)` |
| Protecting a resource across `await` in a loop | `SemaphoreSlim`, shared field |
| Cross-process locking | `Mutex` (named) — not `SemaphoreSlim` |

If the critical section contains no `await`, `lock` is still the better
choice: it is cheaper, it cannot be forgotten in a `finally` (the
compiler generates it), and it is obviously correct at a glance.

## Key Takeaways

- `await` inside a `lock` block is a compile error (CS1996), and
  `Monitor` is thread-affine — it cannot survive an `await` that resumes
  on another thread.
- `SemaphoreSlim(1, 1)` with `WaitAsync` is the async lock: one holder
  at a time, suspending instead of blocking a thread.
- Always release in a `finally` — one unhandled exception without a
  release deadlocks every later caller permanently.
- `SemaphoreSlim(5, 5)` throttles to 5 concurrent holders: 100 callers
  proceed in ⌈100/5⌉ = 20 waves (verified by hand).
- The semaphore must be a shared field — a fresh one per call protects
  nothing — and it must never be disposed while callers are waiting.
- If the critical section has no `await`, use `lock`: it is cheaper and
  the compiler writes the `finally` for you.
