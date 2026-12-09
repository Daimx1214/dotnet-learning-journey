# ReaderWriterLockSlim in C#

A plain `lock` lets one thread in at a time, even when ten threads only
want to read. `ReaderWriterLockSlim` lets many readers in at once and
gives a writer exclusive access, which is a big win for read-heavy shared
data such as an in-memory cache or a lookup table that is rebuilt rarely.

## The three lock modes

```csharp
private readonly ReaderWriterLockSlim _lock = new();
private readonly Dictionary<string, string> _cache = new();

public string? Get(string key)
{
    _lock.EnterReadLock();
    try
    {
        return _cache.TryGetValue(key, out var value) ? value : null;
    }
    finally
    {
        _lock.ExitReadLock();
    }
}

public void Set(string key, string value)
{
    _lock.EnterWriteLock();
    try
    {
        _cache[key] = value;
    }
    finally
    {
        _lock.ExitWriteLock();
    }
}
```

- `EnterReadLock` — shared: any number of readers may hold it at once,
  but a writer waits until every reader has left.
- `EnterWriteLock` — exclusive: no readers and no other writer while held.
- `EnterUpgradeableReadLock` — one thread may hold it (alongside ordinary
  readers); it may later upgrade to a write lock without releasing the
  read lock first. Use it when a read usually suffices but sometimes
  needs a write, e.g. "read, and only insert if the key is missing":

```csharp
public string GetOrAdd(string key, Func<string> factory)
{
    _lock.EnterUpgradeableReadLock();
    try
    {
        if (_cache.TryGetValue(key, out var existing))
            return existing;

        var value = factory();
        _lock.EnterWriteLock();
        try
        {
            _cache[key] = value;
        }
        finally
        {
            _lock.ExitWriteLock();
        }
        return value;
    }
    finally
    {
        _lock.ExitUpgradeableReadLock();
    }
}
```

Only one upgradeable reader may exist at a time, so a second thread
asking for it blocks — keep the upgradeable section short.

## Recursion policy

By default the lock forbids recursion: a thread that already holds a read
lock and calls `EnterReadLock` again throws `LockRecursionException`.
Pass `LockRecursionPolicy.SupportsRecursion` to the constructor to allow
it, but prefer restructuring the code instead — recursion makes lock
ownership hard to reason about and is slower. Note that a thread holding
a read lock can never upgrade to a write lock directly; that is what the
upgradeable lock is for.

## Timeouts and avoiding deadlocks

The `TryEnter*` overloads take a timeout and return `false` instead of
blocking forever, which is how you avoid a thread stuck forever on a lock
held by a crashed or deadlocked writer:

```csharp
if (!_lock.TryEnterReadLock(TimeSpan.FromSeconds(2)))
{
    throw new TimeoutException("Could not acquire read lock in time.");
}
try
{
    // read shared state
}
finally
{
    _lock.ExitReadLock();
}
```

Rules that prevent deadlocks: always release in a `finally`, never hold a
reader lock while waiting on another lock in the opposite order
elsewhere, and never call unknown code (events, callbacks, virtual
methods) while holding the lock.

## Disposal and when not to use it

`ReaderWriterLockSlim` implements `IDisposable` — dispose it when the
owning object is disposed, and never use it after disposal. It is also
heavier than a plain `lock`: for very short critical sections or roughly
equal read/write traffic, a simple `lock` is faster because the reader
lock has more bookkeeping. And like `lock`, it must never be held across
an `await` — it is a thread-affinity lock, so use `SemaphoreSlim` for
async code.

| Approach | Readers | Writers | Best for |
|---|---|---|---|
| `lock` | 1 at a time | 1 at a time | Short sections, balanced traffic |
| `ReaderWriterLockSlim` | Many at once | Exclusive | Read-heavy data, rare writes |
| `SemaphoreSlim` | Configurable | Configurable | Async code, throttling |

## Key Takeaways

- `ReaderWriterLockSlim` allows concurrent readers and exclusive writers, ideal for read-heavy shared data.
- Use `EnterUpgradeableReadLock` when a read may need to become a write; a plain read lock can never upgrade.
- Recursion is forbidden by default and throws `LockRecursionException`; prefer restructuring over `SupportsRecursion`.
- Use `TryEnterReadLock` / `TryEnterWriteLock` with a timeout so a stuck lock fails loudly instead of hanging forever.
- Always release in `finally`, dispose the lock, and never hold it across an `await`.
