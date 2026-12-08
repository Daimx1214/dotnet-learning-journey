# CountdownEvent in System.Threading

`CountdownEvent` (in `System.Threading`) is a synchronisation
primitive that unblocks waiting threads once a counter reaches
zero. You create it with an initial count, each worker calls
`Signal()` when it finishes, and the coordinating thread calls
`Wait()` to block until every worker has signalled. It is the
simplest fit for "fork N tasks, join them all" when the tasks
are not easily awaited — for example work handed to raw threads
or a thread pool where you cannot collect `Task` objects.

## Core Members

- `new CountdownEvent(int initialCount)` — sets the counter.
  `initialCount` must be non-negative; zero means already set.
- `Signal()` — decrements the count by one; when it reaches
  zero the event becomes set and all waiters are released.
  Calling `Signal()` when the count is already zero throws
  `InvalidOperationException`, so every worker must signal
  exactly once.
- `Wait()` / `Wait(TimeSpan)` / `Wait(int)` — blocks until the
  count reaches zero (or the timeout expires; the `Wait` overloads
  returning `bool` report whether the event was set in time).
- `AddCount(int)` — raises the count, for example when a worker
  discovers extra sub-work. It throws if the event is already
  set; `TryAddCount` returns `false` instead of throwing.
- `Reset()` / `Reset(int count)` — re-arms the event with the
  initial count or a new count, so the same instance can be
  reused for another round. Only reset it when the count is
  already zero (or you are certain no thread is still
  signalling); resetting mid-flight is a race.
- `CurrentCount` and `IsSet` — read the state without blocking.

Unlike `ManualResetEventSlim`, the count is what gates the
release — no thread ever calls `Set()` directly. Unlike
`Barrier`, the participants are not fixed: workers just signal
and leave, and the count can grow with `AddCount`.

```csharp
using System.Threading;

// Download 3 files in parallel; continue only when all are done.
string[] urls =
{
    "https://example.com/a.zip",
    "https://example.com/b.zip",
    "https://example.com/c.zip",
};

using var done = new CountdownEvent(urls.Length);
var client = new HttpClient();

foreach (string url in urls)
{
    ThreadPool.QueueUserWorkItem(_ =>
    {
        try
        {
            byte[] bytes = client.GetByteArrayAsync(url).Result;
            File.WriteAllBytes(Path.GetFileName(url), bytes);
            Console.WriteLine($"Downloaded {url} ({bytes.Length} bytes)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed {url}: {ex.Message}");
        }
        finally
        {
            done.Signal(); // always signal, even on failure
        }
    });
}

bool allDone = done.Wait(TimeSpan.FromSeconds(30));
Console.WriteLine(allDone
    ? "All downloads finished."
    : $"Timed out with {done.CurrentCount} download(s) still pending.");
```

## The `finally` Rule

The example signals in a `finally` block. This is not style —
it is the correctness rule for `CountdownEvent`. If a worker
throws before signalling, `Wait()` blocks forever (or until the
timeout, if one was given). Any code path that can leave a worker
without signalling must be closed: exceptions, early returns,
and cancellation all need the `Signal()` in `finally`.

## Dynamic Work with AddCount

When the amount of work is not known up front, start with a
count of 1 for the "discovery" phase, then `AddCount` for each
piece of work found, and `Signal` once discovery is done:

```csharp
using var done = new CountdownEvent(1); // 1 = the crawler itself

void Crawl(string page)
{
    done.AddCount(1); // one more page to wait for
    ThreadPool.QueueUserWorkItem(_ =>
    {
        try
        {
            foreach (string link in FetchLinks(page))
                Crawl(link); // each child adds its own count
        }
        finally { done.Signal(); }
    });
}

Crawl("https://example.com");
done.Signal();          // discovery phase finished
done.Wait();            // returns when every page is crawled
```

The initial count of 1 keeps the event from being set before
the first `AddCount` runs — a classic race if the count starts
at zero.

## When to Use It

- Joining a fixed number of parallel workers when you do not
  have `Task` objects to `await` (raw threads, `ThreadPool`
  work items, callbacks from a library).
- Fan-out/fan-in coordination with a dynamic number of workers,
  via the initial-count-of-1 pattern above.
- Test harnesses that must wait for background work to finish
  before asserting.

## Trade-Offs

- If you do have `Task` objects, `await Task.WhenAll(...)` is
  simpler, exception-friendly, and cancellation-aware —
  prefer it. `CountdownEvent` earns its place when tasks are
  not available.
- A missed `Signal()` deadlocks the waiter, and an extra
  `Signal()` throws. Both failure modes are silent until
  runtime, so keep the signal in `finally` and count carefully.
- It is a one-shot gate per round: reusing it needs an explicit
  `Reset`, and `WaitHandle` interop is available through the
  `WaitHandle` property if legacy code needs it.

## Key Takeaways

- `CountdownEvent` releases waiters when its counter reaches
  zero; workers decrement it with `Signal()`, the coordinator
  blocks with `Wait()`.
- `Signal()` in a `finally` block is mandatory: a worker that
  throws without signalling deadlocks the waiter.
- `AddCount` grows the count for dynamic work; start with a
  count of 1 for the discovery phase so the event cannot be
  set before the first piece of work is registered.
- `Signal()` on an already-zero count throws
  `InvalidOperationException`; use `TryAddCount` when the
  event may already be set.
- Prefer `await Task.WhenAll` when you have tasks; use
  `CountdownEvent` for raw threads, thread-pool work items,
  and callback-based fan-out.
