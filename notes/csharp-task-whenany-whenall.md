# Task.WhenAny and Task.WhenAll: Semantics and Pitfalls

When several asynchronous operations can run concurrently — three API calls,
a batch of file downloads — `Task.WhenAll` and `Task.WhenAny` coordinate
them. They look simple, but their exception and cancellation behavior
surprises many developers, so it is worth knowing exactly what each returns.

## Task.WhenAll: Wait for Everything

```csharp
Task<string> a = GetStringAsync("https://api.example.com/a");
Task<string> b = GetStringAsync("https://api.example.com/b");
Task<string> c = GetStringAsync("https://api.example.com/c");

string[] results = await Task.WhenAll(a, b, c);
// results[0] is a's result, results[1] is b's, results[2] is c's,
// regardless of which finished first.
```

Key semantics:

- Results come back in input order, not completion order.
- The returned task completes only when **all** inputs complete.
- If any task faults, `WhenAll` faults — but only after every task has
  finished. Awaiting it throws just the first exception, while the task's
  `Exception` property holds an `AggregateException` with all of them.
- If no task faults but some are cancelled, the result is cancelled.

```csharp
var all = Task.WhenAll(task1, task2);
try { await all; }
catch (Exception ex)
{
    // ex is only the first failure; inspect all.Exception.InnerExceptions
    // to see every failure.
}
```

## Task.WhenAny: First One Wins

```csharp
Task<string> fastest = await Task.WhenAny(a, b, c);
string winner = await fastest; // still need to await the inner task
```

`WhenAny` returns the first task to complete — successfully, faulted, or
cancelled. It never throws because an input faulted; the exception surfaces
only when you await the winning task itself. The losing tasks keep running;
`WhenAny` does not cancel them.

## Worked Example: Timeout Pattern

The classic use of `WhenAny` is racing work against a delay:

```csharp
static async Task<string> GetWithTimeoutAsync(string url, TimeSpan timeout)
{
    using var cts = new CancellationTokenSource();
    Task<string> work = http.GetStringAsync(url, cts.Token);
    Task delay = Task.Delay(timeout);

    Task finished = await Task.WhenAny(work, delay);
    if (finished == delay)
    {
        cts.Cancel(); // stop the abandoned work
        throw new TimeoutException($"No response within {timeout}.");
    }
    return await work;
}
```

Cancelling through the token is essential: without it, the abandoned request
keeps consuming a connection and may throw later with nobody observing it.
(.NET 6+ also offers `task.WaitAsync(timeout)`, which wraps this pattern.)

## Worked Example: Timing

If three calls take 300 ms, 500 ms, and 200 ms and start together,
`await Task.WhenAll(...)` finishes in about 500 ms (the slowest), not
300 + 500 + 200 = 1,000 ms as sequential awaits would. `WhenAny` returns
after about 200 ms with the third task as the winner.

## Common Pitfalls

- Awaiting tasks one by one in a loop and losing all concurrency; start them
  first, then `WhenAll`.
- Assuming `WhenAll` throws every exception; `await` surfaces only the first.
- Forgetting that `WhenAny` losers keep running and can fault unobserved.
- Using `WhenAny` for timeouts without cancelling the losing work.
- Passing a huge unbounded list to `WhenAll` (e.g. 10,000 HTTP calls) and
  exhausting connections; throttle with `SemaphoreSlim` or `Parallel`.
- Mixing in `.Result`/`.Wait()`, which can deadlock and wraps exceptions.

## Key Takeaways

- `WhenAll`: all must finish; results in input order; await throws the first
  exception, `Exception` aggregates them all.
- `WhenAny`: returns the first finisher; losers keep running unless cancelled.
- Race `WhenAny` against `Task.Delay` for timeouts, and cancel the loser.
- Concurrent start + `WhenAll` costs the slowest task, not the sum.
