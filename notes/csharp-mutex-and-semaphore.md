# Mutex and Semaphore in C#

A `Mutex` and a `Semaphore` are both synchronization primitives that can work across processes, unlike `lock` (which is process-local) and `SemaphoreSlim` (which is in-process only). A mutex grants exclusive access to one owner at a time; a semaphore grants access to up to N concurrent owners.

## Mutex: One Owner at a Time

A `Mutex` is a mutual-exclusion lock. Only one thread — in one process — can own it at a time. Other threads block until the owner calls `ReleaseMutex()`.

```csharp
using var mutex = new Mutex(initiallyOwned: false, name: "MyApp.SingleInstance");

if (!mutex.WaitOne(TimeSpan.FromSeconds(5)))
{
    Console.WriteLine("Another instance is already running.");
    return;
}

try
{
    // Exclusive work goes here.
}
finally
{
    mutex.ReleaseMutex();
}
```

Always pair `WaitOne` with `ReleaseMutex` in a `finally` block. Releasing a mutex from a thread that does not own it throws `ApplicationException`, and calling `ReleaseMutex` twice throws as well — a mutex tracks its owner thread.

## Named Mutexes and Cross-Process Coordination

Passing a `name` to the constructor creates a system-wide named mutex, visible to every process on the machine. The classic use is enforcing a single instance of an application:

```csharp
bool createdNew;
using var mutex = new Mutex(initiallyOwned: true, name: "Global\\MyApp.SingleInstance", out createdNew);

if (!createdNew)
{
    Console.WriteLine("Already running. Exiting.");
    return;
}

// This process owns the mutex until it exits.
```

Prefixing the name with `Global\` makes the mutex visible across terminal-server sessions; without a prefix it lives in the session namespace (`Local\`). `createdNew` tells you whether you created the mutex or opened an existing one — if it already existed, another process is running. Because a named mutex is a kernel object, it survives even if the owning process crashes (the OS releases it), which is exactly why it is reliable for single-instance checks.

## Abandoned Mutexes

If a thread exits (or its process dies) while owning a mutex, the next thread that waits on it gets an `AbandonedMutexException`. The exception means the mutex is now yours — the previous owner abandoned it, and the protected state may be inconsistent.

```csharp
try
{
    mutex.WaitOne();
}
catch (AbandonedMutexException)
{
    // We now own the mutex, but the shared state may be half-updated.
    // Re-validate or rebuild the state before using it.
}

try
{
    // Work with the (possibly repaired) shared state.
}
finally
{
    mutex.ReleaseMutex();
}
```

Treat an abandoned mutex as a data-corruption warning, not as a normal path. Design shared state so it can be re-validated after an abandonment, or keep the critical section short enough that abandonment is rare.

## Semaphore: N Concurrent Owners

A `Semaphore` allows up to a fixed number of concurrent owners. Construct it with an initial count and a maximum count:

```csharp
// At most 3 threads may enter; initially all 3 slots are free.
using var semaphore = new Semaphore(initialCount: 3, maximumCount: 3);

semaphore.WaitOne();
try
{
    // At most 3 threads are here at once.
}
finally
{
    semaphore.Release();
}
```

Unlike a mutex, a semaphore has no owner: any thread may call `Release()`, and `Release()` returns the previous count. Calling `Release()` more times than `WaitOne()` was called throws `SemaphoreFullException` once the count hits the maximum. Named semaphores also work cross-process, with the same `Global\` / `Local\` naming rules.

## Semaphore vs SemaphoreSlim

| Feature | `Semaphore` | `SemaphoreSlim` |
| --- | --- | --- |
| Scope | Cross-process (named) | In-process only |
| Backing | OS kernel object | Lightweight, user-mode spin then kernel wait |
| Async support | No (`WaitOne` blocks) | Yes (`WaitAsync`) |
| Cost | Higher (kernel transition per wait) | Lower for short waits |
| Owner tracking | None | None |

Use `SemaphoreSlim` for in-process throttling, especially in async code — it is the only one of the two with `WaitAsync`. Use a named `Semaphore` when the limit must span processes, for example capping how many instances of a worker may run at once.

```csharp
var slim = new SemaphoreSlim(initialCount: 2, maxCount: 2);

await slim.WaitAsync();
try
{
    await CallExternalApiAsync();
}
finally
{
    slim.Release();
}
```

## When Each Fits

- **Mutex**: exclusive access to a shared resource, single-instance apps, cross-process exclusive locks. One owner, strict ownership rules.
- **Semaphore**: throttling to N concurrent users of a resource (connection pool slots, parallel API calls, licensed seats). No owner tracking.
- **`SemaphoreSlim`**: the default choice inside one process, especially with `async`/`await`.
- **`lock` / `Monitor`**: the cheapest option when the lock never leaves the process and no timeout or cross-process behaviour is needed. A `Mutex` is slower because every wait is a kernel transition, so do not use it where a plain `lock` will do.

## Key Takeaways

- A `Mutex` allows exactly one owner; always release it in a `finally` block, from the owning thread.
- A named mutex (`Global\MyApp.SingleInstance`) is the reliable way to enforce a single running instance of an app.
- An `AbandonedMutexException` hands you ownership but warns the shared state may be inconsistent — re-validate it.
- A `Semaphore` caps concurrent owners at N and has no owner tracking; exceeding the maximum count on release throws.
- Prefer `SemaphoreSlim` for in-process and async work; reserve `Mutex` and named `Semaphore` for cross-process coordination.
