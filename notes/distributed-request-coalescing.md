# Request Coalescing (Single-Flight)

Request coalescing, also called single-flight, collapses many concurrent identical requests into one upstream call and shares the result with all waiters. It protects databases and downstream services from stampedes when a popular cache entry expires or a hot key is requested by everyone at once.

## How It Works

- Key each in-flight operation (for example, by cache key or product id) in a concurrent dictionary.
- The first caller for a key starts the upstream work; later callers for the same key attach to the same task instead of starting their own.
- When the work completes, every waiter receives the same result (or the same exception).
- Remove the key once the operation finishes so the next caller starts fresh work or reads the now-warm cache.
- Combine with a cache: coalescing handles the concurrent burst, the cache handles later requests.

## Worked Example

- A product page cache entry expires while `500` requests for the same product arrive concurrently.
- Without coalescing, all `500` miss the cache and query the database.
- With coalescing, `1` query runs and `499` requests wait for its result: a reduction of `(500 - 1) / 500 = 99.8%` in database queries for that burst.
- If each query costs `5 ms` of database CPU, the uncoalesced burst costs `500 x 5 = 2500 ms` of CPU, versus `5 ms` coalesced.
- Waiters still pay latency: they wait for the single query (say `80 ms`) instead of their own, so user-visible latency is similar while backend load collapses.

## Code Sketch

```csharp
public sealed class SingleFlight<T>
{
    private readonly ConcurrentDictionary<string, Lazy<Task<T>>> _inFlight = new();

    public Task<T> RunAsync(string key, Func<Task<T>> factory)
    {
        Lazy<Task<T>> lazy = _inFlight.GetOrAdd(
            key, _ => new Lazy<Task<T>>(factory));

        return AwaitAndCleanUp(key, lazy);
    }

    private async Task<T> AwaitAndCleanUp(string key, Lazy<Task<T>> lazy)
    {
        try
        {
            return await lazy.Value;
        }
        finally
        {
            // Remove only if it is still this entry.
            ((IDictionary<string, Lazy<Task<T>>>)_inFlight)
                .Remove(new KeyValuePair<string, Lazy<Task<T>>>(key, lazy));
        }
    }
}
```

- Coalescing is per-process; across many instances, each instance still makes one upstream call, so total calls scale with instance count.
- If the single operation fails, all waiters fail together — decide whether waiters should retry or receive the error.
- Keys must capture everything that changes the result (tenant, permissions, locale), or callers may receive someone else's data.

## Key Takeaways

- Single-flight turns a cache stampede of N identical requests into one upstream call.
- It complements caching: coalescing for concurrency, cache for reuse over time.
- Correct keying and failure handling are where most bugs hide.
