# ThreadLocal<T> and [ThreadStatic] in C#

Per-thread storage gives every thread its own private copy of a value. The two mechanisms in .NET are `ThreadLocal<T>` and the `[ThreadStatic]` attribute. Both solve the same problem — mutable state that must not be shared between threads — but they differ in lifetime, initialization, and safety.

## Why Per-Thread Storage Exists

Some values are expensive to create, not thread-safe, or simply logically per-thread: a random-number generator, a database connection in a thread-per-request model, or a reusable buffer. Locking around a shared instance serializes all threads; giving each thread its own instance removes the contention entirely.

```csharp
// Without per-thread storage, Random would need a lock (it is not thread-safe).
var random = new Random();

// With ThreadLocal<T>, each thread gets its own Random — no lock needed.
var threadRandom = new ThreadLocal<Random>(() => new Random());
int value = threadRandom.Value.Next(100);
```

## ThreadLocal<T> Basics

`ThreadLocal<T>` creates one value per thread, lazily, using the factory you supply:

```csharp
var perThreadCounter = new ThreadLocal<int>(() => 0);

Parallel.For(0, 100, _ =>
{
    perThreadCounter.Value++; // Each thread increments only its own copy.
});

foreach (int count in perThreadCounter.Values)
{
    Console.WriteLine($"A thread processed {count} items.");
}
```

`Value` triggers the factory on first access from a thread. `Values` enumerates the value of every thread that has created one. `IsValueCreated` tells you whether the current thread has initialized its value yet — useful when initialization is expensive and you want to skip work for threads that never needed the value.

```csharp
var buffer = new ThreadLocal<byte[]>(() => new byte[4096], trackAllValues: true);

if (!buffer.IsValueCreated)
{
    Console.WriteLine("This thread has not allocated its buffer yet.");
}
```

Pass `trackAllValues: true` only when you need `Values`, because tracking every thread's value costs extra bookkeeping. The default (`false`) is cheaper and is enough when each thread only ever touches its own copy.

## Dispose Matters

`ThreadLocal<T>` holds a reference to every value it created, and those references live as long as the `ThreadLocal<T>` itself. On long-lived objects (a static field, a singleton service) that means the per-thread values are never collected until you call `Dispose()`:

```csharp
var local = new ThreadLocal<ExpensiveResource>(() => new ExpensiveResource());

try
{
    // Use local.Value on this thread.
}
finally
{
    local.Dispose(); // Releases all per-thread values.
}
```

If the values implement `IDisposable`, dispose them yourself before disposing the `ThreadLocal<T>` — `Dispose()` on the `ThreadLocal<T>` does not dispose the individual values. Forgetting this is a slow memory leak in thread-pool scenarios, where threads are reused indefinitely.

## [ThreadStatic] Attribute

`[ThreadStatic]` marks a static field so each thread gets its own copy:

```csharp
[ThreadStatic]
private static int _threadCounter;

[ThreadStatic]
private static StringBuilder? _builder;

public static StringBuilder GetBuilder()
{
    _builder ??= new StringBuilder();
    return _builder;
}
```

`[ThreadStatic]` is older, lighter, and has no allocation of its own — but it has sharp edges. It can only be applied to `static` fields, and it cannot be applied to instance fields. It also does not work on `static` fields of generic types in the way you might expect (each closed generic type gets its own set, which can surprise).

## ThreadStatic Pitfalls

The biggest pitfall is initialization: a `[ThreadStatic]` field is initialized to its default value (`null`, `0`, `false`) on every thread, and a static field initializer runs only once — on the first thread that touches the type.

```csharp
[ThreadStatic]
private static int _seed = 42; // Runs ONCE, on one thread only!

// Every other thread sees _seed == 0, not 42.
```

Never rely on a field initializer for `[ThreadStatic]` fields. Lazily initialize on first use instead (`_builder ??= new StringBuilder()`), exactly as in the example above. The same trap applies to static constructors: they run once per type, not once per thread.

A second pitfall is async: per-thread storage does not flow across `await`. When an `async` method resumes, it may continue on a different thread, so a value stored in `ThreadLocal<T>` or `[ThreadStatic]` before the `await` may be absent — or belong to a different logical operation — after it.

```csharp
[ThreadStatic]
private static string? _currentUser;

async Task HandleRequestAsync(string user)
{
    _currentUser = user;
    await DoWorkAsync();
    // _currentUser may now be null, or another request's user,
    // because the continuation can run on a different thread.
    Console.WriteLine(_currentUser);
}
```

For values that must flow across awaits, use `AsyncLocal<T>` instead (see the ExecutionContext note). Per-thread storage is for genuinely thread-bound state, not for request-scoped data in async code.

## ThreadLocal<T> vs [ThreadStatic]

| Feature | `ThreadLocal<T>` | `[ThreadStatic]` |
| --- | --- | --- |
| Initialization | Factory runs per thread | Field initializer runs once only — must lazy-init |
| Applies to | Any field or local | `static` fields only |
| Enumerate all values | Yes, with `trackAllValues: true` | No |
| `IsValueCreated` check | Yes | No (check for `null`/default yourself) |
| Disposal | `Dispose()` releases all values | Manual cleanup per thread |
| Async flow | Does not flow across `await` | Does not flow across `await` |

Prefer `ThreadLocal<T>` in new code: its factory-based initialization removes the most common `[ThreadStatic]` bug, and `IsValueCreated` plus `Values` make it observable. Reach for `[ThreadStatic]` only in hot paths where the extra allocation of a `ThreadLocal<T>` object is measurable.

## Key Takeaways

- Per-thread storage removes lock contention by giving each thread its own copy of a value.
- `ThreadLocal<T>` initializes lazily per thread via a factory; use `IsValueCreated` to test and `Dispose()` to release values.
- `[ThreadStatic]` field initializers run only once, so every thread except the first sees the default value — always lazy-initialize.
- Neither mechanism flows across `await`; use `AsyncLocal<T>` for values that must follow an async operation.
- Prefer `ThreadLocal<T>` in new code and reserve `[ThreadStatic]` for measured hot paths.
