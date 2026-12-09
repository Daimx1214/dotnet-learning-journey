# ConditionalWeakTable in C#

`ConditionalWeakTable<TKey, TValue>` attaches extra data to an object
without owning it. The table holds the key weakly: when nothing else
references the key object, the entry disappears and the value becomes
eligible for collection too. That is the whole point — attaching state
to objects you do not control, without leaking memory.

## The problem it solves

Suppose a library wants to remember something per `HttpRequest` or per
third-party object it cannot modify — a parsed cache, a correlation id, a
per-object counter. A normal `Dictionary<object, T>` keeps the key alive
forever, so every object ever seen stays in memory: a leak. A
`ConditionalWeakTable` does not keep the key alive, so entries vanish
along with their objects.

This is called ephemeron semantics: the value is kept alive only while
the key is alive, and the key is kept alive only by something other than
the table. The table never extends an object's lifetime.

## Core API

```csharp
private static readonly ConditionalWeakTable<Widget, WidgetState> _states = new();

public static WidgetState GetState(Widget widget) =>
    _states.GetOrCreateValue(widget);

public sealed class WidgetState
{
    public int RenderCount { get; set; }
    public string? LastTheme { get; set; }
}
```

- `Add(key, value)` — adds a pair; throws `ArgumentException` if the key
  already has a value.
- `GetOrCreateValue(key)` — returns the existing value, or creates one
  with the parameterless constructor and adds it atomically. The common
  choice for lazy per-object state.
- `GetValue(key, createValueCallback)` — like `GetOrCreateValue` but the
  value comes from a factory delegate that receives the key.
- `TryGetValue(key, out value)` — reads without creating.
- `Remove(key)` — drops the entry; returns `false` if there was none.

All operations are thread-safe, so one static table can serve the whole
process without an external lock.

## Event handlers and interop use cases

The classic use case is storing per-object data in a framework or library
that must not keep user objects alive:

```csharp
// Remember a cleanup action per stream, without keeping the stream alive.
private static readonly ConditionalWeakTable<Stream, Action> _cleanups = new();

public static void RegisterCleanup(Stream stream, Action cleanup) =>
    _cleanups.Add(stream, cleanup);

public static bool TryRunCleanup(Stream stream)
{
    if (_cleanups.TryGetValue(stream, out var cleanup))
    {
        cleanup();
        return true;
    }
    return false;
}
```

Other real uses: attaching a `CancellationToken` or correlation id to an
object handed to you by a caller; associating compiled expressions or
reflection metadata with a `Type` you do not own; interop layers that map
a native handle wrapper to managed state; and test helpers that tag
objects with expectations without changing their type.

Note what it is not: it is not a cache. A cache wants entries to survive
while they are useful; this table drops an entry the moment the key is
unreferenced, even if the value would still be useful. For caches, use a
`Dictionary` with an eviction policy (or `MemoryCache`).

## Rules and gotchas

- **Keys must be reference types**, and the value is held strongly only
  while the key lives. If the value references the key, that is fine —
  the pair is collected together.
- **Values must not be the key itself**, and a value that holds a strong
  reference to a *different* key can keep that key alive indirectly.
- The table is **not enumerable**: you cannot list its contents, because
  entries can vanish at any GC. Design around `TryGetValue`, not
  iteration.
- Creating a value is lazy and atomic: two threads calling
  `GetOrCreateValue` for the same key get the same instance.
- Prefer `GetValue(key, factory)` over `Add` when the value is expensive
  to build — the factory runs only if the key has no value yet.

## Key Takeaways

- `ConditionalWeakTable` attaches data to objects you do not own, without extending their lifetime.
- Entries disappear automatically when the key is no longer referenced anywhere else — no leak, no manual cleanup.
- `GetOrCreateValue` is the workhorse for lazy per-object state; `TryGetValue` reads without creating.
- It is thread-safe, but not enumerable — never design code that needs to list all attached entries.
- Use it for per-object metadata (event handlers, interop state, diagnostics), not as a cache.
