# Task Timeout Patterns in C#

An async operation that never finishes is worse than one that fails: it
holds a thread, a connection, or a user's patience forever. Every
`await` on I/O you do not control should have a timeout, and the timeout
must actually cancel the work — not just stop waiting for it.

## CancellationTokenSource with CancelAfter

The cleanest pattern: create a `CancellationTokenSource`, arm it with
`CancelAfter`, and pass its token to the operation. When the time runs
out the token is cancelled, and a well-behaved async method throws
`OperationCanceledException` and stops its work.

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
// equivalent: cts.CancelAfter(TimeSpan.FromSeconds(10));

try
{
    var data = await httpClient.GetStringAsync(url, cts.Token);
}
catch (OperationCanceledException)
{
    // Either the timeout fired, or someone cancelled the CTS.
}
```

`HttpClient` also has its own `Timeout` property (default 100 seconds),
but a per-call token gives a different timeout per call and a clear
cancellation path. Note that `OperationCanceledException` is also what a
manual cancel produces — check `cts.IsCancellationRequested` if you need
to tell the two apart.

## WhenAny plus TimeoutException

When the operation accepts no `CancellationToken` (a third-party library
call, for example), race it against a delay and throw yourself:

```csharp
var work = SomeLibraryCallAsync(); // no token accepted
var timeout = Task.Delay(TimeSpan.FromSeconds(5));

var finished = await Task.WhenAny(work, timeout);
if (finished == timeout)
{
    throw new TimeoutException("The operation did not finish in 5 seconds.");
}

await work; // propagates the real result or exception
```

Be honest about what this does: the work keeps running in the background
after the timeout — it is not cancelled. That is acceptable when the work
is harmless (a cache lookup) and dangerous when it holds a resource or
writes data. Only use this pattern when real cancellation is impossible,
and prefer a token whenever the API offers one.

## Linked cancellation tokens

Often two cancellation sources must both be able to stop the work: a
timeout and the caller's own token (for example the request-aborted
token in ASP.NET Core). `CreateLinkedTokenSource` combines them — the
linked token cancels when either source cancels:

```csharp
public async Task<string> FetchWithTimeoutAsync(
    string url, CancellationToken callerToken)
{
    using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    using var linked = CancellationTokenSource.CreateLinkedTokenSource(
        callerToken, timeoutCts.Token);

    return await httpClient.GetStringAsync(url, linked.Token);
}
```

Dispose the linked source (and the timeout source) with `using` — each
one registers callbacks on its parents, and undisposed sources are a
small, real leak on long-lived processes.

## Timeout per attempt, with retry

A timeout usually means "try again", not "give up". Put the timeout
inside the retry loop so each attempt gets a fresh budget:

```csharp
public async Task<T> WithRetryAsync<T>(
    Func<CancellationToken, Task<T>> operation,
    int maxAttempts = 3,
    TimeSpan? perAttemptTimeout = null)
{
    var timeout = perAttemptTimeout ?? TimeSpan.FromSeconds(10);

    for (int attempt = 1; attempt <= maxAttempts; attempt++)
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            return await operation(cts.Token);
        }
        catch (OperationCanceledException) when (attempt < maxAttempts)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt));
        }
    }

    throw new TimeoutException($"Operation failed after {maxAttempts} attempts.");
}
```

A fresh `CancellationTokenSource` per attempt matters: a cancelled token
stays cancelled, so reusing the first attempt's token would fail the
second attempt instantly. The small backoff (`200 * attempt` ms) keeps
retries from hammering a struggling service.

## Why not Task.Wait with a timeout

```csharp
// Do NOT do this with async code:
bool finished = task.Wait(TimeSpan.FromSeconds(5));
```

`Task.Wait(timeout)` blocks the calling thread until the task finishes
or the time runs out, and it does not cancel the task. On a UI thread it
freezes the UI; in ASP.NET (classic) it can deadlock when the async
method needs the same context to complete; and it wraps exceptions in
`AggregateException`. The async equivalents are `await` with a
cancellation token, or `Task.WhenAny` with `Task.Delay` as shown above.

| Pattern | Cancels the work? | Use when |
|---|---|---|
| `CancellationTokenSource.CancelAfter` | Yes | The API accepts a token (the default choice) |
| `Task.WhenAny` + `Task.Delay` | No — work continues | The API accepts no token |
| Linked `CancellationTokenSource` | Yes | Timeout plus a caller token must both apply |
| `Task.Wait(timeout)` | No | Never for async code |

## Key Takeaways

- Prefer `CancellationTokenSource` with `CancelAfter` and pass the token through; the work genuinely stops on timeout.
- `Task.WhenAny` + `Task.Delay` only stops waiting, not the work — use it only when no token is available.
- Combine a timeout with the caller's token via `CreateLinkedTokenSource`, and dispose both sources.
- For retries, create a fresh token source per attempt so each attempt gets its full timeout budget.
- Never use `Task.Wait(timeout)` on async code: it blocks, deadlocks, and never cancels anything.
