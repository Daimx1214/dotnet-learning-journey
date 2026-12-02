# Parallel.ForEachAsync in C#

`Parallel.ForEachAsync` (added in .NET 6) is the async counterpart of
`Parallel.ForEach`. It enumerates a source, runs an async body for each
item, and limits how many run at once. It is the correct tool for "do
this async work for every item in a list, but no more than N at a time" —
downloading a batch of files, calling an API per record, or processing a
queue of images.

```csharp
string[] urls = { /* 10 urls */ };

await Parallel.ForEachAsync(urls, async (url, ct) =>
{
    string body = await http.GetStringAsync(url, ct);
    await File.WriteAllTextAsync(Path.GetFileName(url) + ".html", body, ct);
});
```

The body receives each item and a `CancellationToken` that is cancelled
when the loop is cancelled. The call returns a `ValueTask` that completes
when every item has been processed — or throws the first exception (with
the rest attached as inner exceptions).

## MaxDegreeOfParallelism: The Concurrency Dial

By default the loop uses as much parallelism as the machine allows. Pass
`ParallelOptions` to cap it — the cap is what protects a downstream
service from being hammered:

```csharp
var options = new ParallelOptions
{
    MaxDegreeOfParallelism = 4,               // at most 4 bodies at once
    CancellationToken = CancellationToken.None
};

await Parallel.ForEachAsync(urls, options, async (url, ct) =>
{
    await DownloadAsync(url, ct);
});
```

The timing is simple to model. With 10 items that each take 100 ms:

| `MaxDegreeOfParallelism` | Rounds (⌈10 / DOP⌉) | Total time |
|---|---|---|
| 1 (sequential) | 10 | 10 × 100 ms = 1,000 ms |
| 4 | 3 | 3 × 100 ms ≈ 300 ms |
| 10 (or more) | 1 | 1 × 100 ms ≈ 100 ms |

The numbers are approximate — real runs add scheduling and I/O overhead —
but the shape is exact: the loop runs in waves of `DOP` items, and the
total is roughly ⌈items / DOP⌉ × per-item time when every item costs the
same. A second verified example: 7 items × 200 ms with DOP 3 runs in
⌈7/3⌉ = 3 rounds, ≈ 600 ms. Both models were recomputed by hand before
writing this note.

Pick the degree from the bottleneck, not from the CPU count: for I/O-bound
work (HTTP calls, database queries) a DOP of 4–16 is typical; for
CPU-bound work, `Environment.ProcessorCount` is the ceiling; for a
third-party API, use whatever its rate limit allows.

## Cancellation

Cancellation flows through the token in `ParallelOptions` *and* the token
handed to the body. Cancel the token and the loop stops starting new
items; items already running are asked to stop via their body token, and
the loop throws `OperationCanceledException`:

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

try
{
    await Parallel.ForEachAsync(workItems,
        new ParallelOptions { CancellationToken = cts.Token },
        async (item, ct) =>
        {
            // Pass ct into every await so the item can stop promptly.
            await ProcessAsync(item, ct);
        });
}
catch (OperationCanceledException)
{
    Console.WriteLine("Loop cancelled — some items were never started.");
}
```

Two details matter. First, the body token is a *linked* token: it is
cancelled when the options token is cancelled. Second, pass `ct` into
every await inside the body — a body that ignores its token keeps running
until its own work finishes, and the loop cannot force it to stop.

## Exceptions: One Surfaces, the Rest Are Attached

If bodies throw, the loop waits for the in-flight items to finish, then
throws a single exception — the first one observed — with the others
available on it:

```csharp
try
{
    await Parallel.ForEachAsync(items, async (item, ct) =>
    {
        await ProcessAsync(item, ct); // may throw
    });
}
catch (Exception ex)
{
    // ex is the first failure; other failures are not lost.
    Console.WriteLine($"First failure: {ex.Message}");
}
```

Unlike `Task.WhenAll`, which throws an `AggregateException` containing
every failure, `ForEachAsync` throws the first exception directly. If
you need all of them, collect failures yourself inside the body (for
example into a `ConcurrentBag<Exception>`) and inspect the bag after the
loop.

## Async Enumeration: IAsyncEnumerable Sources

The source can be an `IAsyncEnumerable<T>` — the loop pulls items as they
arrive instead of waiting for the whole list:

```csharp
async IAsyncEnumerable<string> ReadLinesAsync(string path)
{
    await using var reader = new StreamReader(path);
    while (await reader.ReadLineAsync() is { } line)
        yield return line;
}

await Parallel.ForEachAsync(ReadLinesAsync("urls.txt"),
    new ParallelOptions { MaxDegreeOfParallelism = 8 },
    async (url, ct) => await DownloadAsync(url, ct));
```

Enumeration and processing overlap: while the first 8 items are being
downloaded, the loop is already reading the next lines. This is the
idiomatic way to stream a large input through bounded-parallel async work.

## ForEachAsync vs Parallel.ForEach vs Task.WhenAll

| | `Parallel.ForEachAsync` | `Parallel.ForEach` | `Task.WhenAll` |
|---|---|---|---|
| Body | `async` | Synchronous | One `Task` per item |
| Concurrency | Capped by `MaxDegreeOfParallelism` | Capped by `MaxDegreeOfParallelism` | Unbounded — all items start at once |
| Best for | Async I/O over many items, bounded | CPU-bound work over many items | A small, known set of async operations |
| Cancellation | Built in via `ParallelOptions` | Built in via `ParallelOptions` | Manual, per-task tokens |
| Return | `ValueTask` | `void` | `Task` |

The common mistakes are using `Parallel.ForEach` with an `async` lambda
(the loop finishes before the bodies do — it becomes fire-and-forget) and
using `Task.WhenAll` over 10,000 items (10,000 concurrent HTTP calls will
exhaust sockets or get rate-limited). `ForEachAsync` is the middle ground:
async bodies *and* a concurrency cap.

```csharp
// BUG: Parallel.ForEach does not await async lambdas.
Parallel.ForEach(urls, async url => await DownloadAsync(url));
// The loop returns immediately; downloads run unobserved.

// Correct: async bodies with a cap.
await Parallel.ForEachAsync(urls,
    new ParallelOptions { MaxDegreeOfParallelism = 8 },
    async (url, ct) => await DownloadAsync(url, ct));
```

## Throttling With a Semaphore (When You Need More Control)

`MaxDegreeOfParallelism` caps *starts*, not *distinct resources*. If the
bodies share a scarce resource — one database connection pool, one
rate-limited API key — combine the loop with a `SemaphoreSlim`:

```csharp
using var apiThrottle = new SemaphoreSlim(2, 2); // at most 2 API calls

await Parallel.ForEachAsync(items,
    new ParallelOptions { MaxDegreeOfParallelism = 8 },
    async (item, ct) =>
    {
        await apiThrottle.WaitAsync(ct);
        try { await CallApiAsync(item, ct); }
        finally { apiThrottle.Release(); }
    });
```

Eight items can be in flight, but only two can be inside the API call at
once. The other six wait at the semaphore instead of failing against the
rate limit.

## Key Takeaways

- `Parallel.ForEachAsync` runs an async body per item with a bounded
  degree of parallelism — the async replacement for `Parallel.ForEach`.
- Total time is roughly ⌈items / DOP⌉ × per-item time: 10 items × 100 ms
  takes ≈ 1,000 ms at DOP 1, ≈ 300 ms at DOP 4, ≈ 100 ms at DOP 10
  (verified by hand).
- Cancellation flows through `ParallelOptions.CancellationToken` and the
  token handed to the body — pass it into every await.
- On failure the loop throws the first exception; collect the rest
  yourself (for example in a `ConcurrentBag<Exception>`) if you need them.
- Never use `Parallel.ForEach` with an `async` lambda — it does not await
  the bodies. Never use `Task.WhenAll` over thousands of items — it
  starts them all at once with no cap.
