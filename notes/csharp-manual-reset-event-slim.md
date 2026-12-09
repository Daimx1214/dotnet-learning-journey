# ManualResetEventSlim vs AutoResetEvent in C#

Both classes let one thread signal another that something happened, but
they differ in the one thing that matters: after a signal, does the gate
stay open for everyone, or close again after one thread passes?

## ManualResetEventSlim: a gate that stays open

`ManualResetEventSlim` stays signalled until someone calls `Reset`. Every
thread waiting on it is released when `Set` is called, and any thread
that arrives later passes straight through until the event is reset.

```csharp
private readonly ManualResetEventSlim _ready = new(initialState: false);

// Worker threads wait for start-up to finish:
public void Worker()
{
    _ready.Wait(); // blocks until Set() is called
    Console.WriteLine("Starting work.");
}

// Main thread, once initialisation is done:
public void StartAll() => _ready.Set(); // releases ALL waiters, stays open
```

Typical uses: "start" gates where many workers begin together, shutdown
flags (`Set` once, every loop checks `IsSet` or `Wait(0)`), and
initialisation latches where latecomers should not block.

## AutoResetEvent: a gate that closes after one thread

`AutoResetEvent` releases exactly one waiting thread per `Set`, then
automatically returns to the unsignalled state. If no thread is waiting,
the signal is remembered for the next waiter — but only one.

```csharp
private readonly AutoResetEvent _itemAvailable = new(initialState: false);
private readonly Queue<string> _queue = new();
private readonly object _queueLock = new();

// Producer:
public void Enqueue(string item)
{
    lock (_queueLock) _queue.Enqueue(item);
    _itemAvailable.Set(); // wakes exactly one consumer
}

// Consumer:
public void Consume()
{
    while (true)
    {
        _itemAvailable.WaitOne(); // one Set wakes one consumer
        string item;
        lock (_queueLock) item = _queue.Dequeue();
        Console.WriteLine($"Processed {item}");
    }
}
```

Typical uses: producer/consumer handoffs where each item should wake one
worker, and resource pools where one signal means one unit is free.

## Set, Reset, and Wait

| Operation | ManualResetEventSlim | AutoResetEvent |
|---|---|---|
| `Set()` | Opens the gate; stays open, releases all waiters | Releases one waiter (or stores one signal) |
| `Reset()` | Closes the gate manually | Rarely needed — auto-resets after one release |
| `Wait()` / `WaitOne()` | Blocks until set | Blocks until set, then consumes the signal |
| `Wait(TimeSpan)` | Returns `false` on timeout instead of blocking forever | `WaitOne(TimeSpan)` — same behaviour |
| `IsSet` | Current state, cheap to check | No equivalent property — check via `WaitOne(0)` |

Note the naming difference: `ManualResetEventSlim` uses `Wait`, while
`AutoResetEvent` (and the older `ManualResetEvent`) use `WaitOne`.

## Spin-wait behaviour

The "Slim" in `ManualResetEventSlim` is real: for short waits it
spin-waits first — looping briefly on the CPU instead of putting the
thread to sleep — because waking a thread costs far more than a few
microseconds of spinning. The default spin count is tuned for waits that
finish quickly; for long waits it falls back to a kernel wait like the
older classes. `AutoResetEvent` has no slim variant and always uses a
kernel wait, which is fine for waits measured in milliseconds or more but
wasteful for very short ones.

`ManualResetEventSlim` also has `WaitHandle` for interop with
`WaitHandle.WaitAny` / `WaitAll` when a slim event must join a
multi-handle wait.

## When to use each

- **ManualResetEventSlim** — many threads must start together, a flag
  that stays true (shutdown, initialised), or short waits where spinning
  is cheaper than sleeping. Prefer it over `ManualResetEvent` in new code.
- **AutoResetEvent** — one signal, one waiter; producer/consumer queues
  and handoffs. If you need a slim auto-reset, combine a
  `ManualResetEventSlim` with an explicit `Reset` after one waiter passes
  — or use `SemaphoreSlim(0, 1)` / a `Channel<T>` for new designs.
- **Neither** — for async code, use `TaskCompletionSource` or a
  `Channel<T>`; blocking `Wait` on an event ties up a thread.

## Key Takeaways

- `ManualResetEventSlim.Set` releases all waiters and stays open until `Reset`; `AutoResetEvent.Set` releases one waiter and closes itself.
- Use a manual-reset event for start gates and latched flags; use an auto-reset event for one-item-per-signal handoffs.
- The slim variant spin-waits briefly before sleeping, making short waits much cheaper than a kernel wait.
- Always use `Wait` with a timeout where a missed signal could hang the thread forever.
- In async code prefer `TaskCompletionSource` or channels over blocking event waits.
