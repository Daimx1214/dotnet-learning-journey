# The Bulkhead Pattern in ASP.NET Core

A ship's hull is divided into watertight compartments — bulkheads — so flooding in one section does not sink the whole vessel. The bulkhead pattern applies the same idea to software: isolate resources per dependency so that one slow or failing dependency cannot consume everything and take the whole service down with it.

## The Failure It Prevents

Imagine a service that calls a payment API and a recommendations API from the same thread pool. If recommendations suddenly takes 30 seconds per call, those calls pile up holding threads. Soon every thread is stuck waiting on recommendations, and even payment requests — which would have succeeded instantly — cannot get a thread. One non-critical dependency has sunk the service.

## Isolating Resources

The fix is to give each dependency its own bounded pool of concurrency: a separate semaphore, thread pool, or connection pool per dependency. When the recommendations bulkhead is full, extra recommendations calls are rejected or degraded immediately, while payments keep their reserved capacity.

```csharp
public class RecommendationsClient
{
    // At most 10 concurrent calls to this dependency, ever.
    private static readonly SemaphoreSlim Gate = new(10, 10);
    private readonly HttpClient _http;

    public RecommendationsClient(HttpClient http) => _http = http;

    public async Task<string[]> GetAsync(CancellationToken ct)
    {
        // Fail fast instead of queueing behind a sick dependency.
        if (!await Gate.WaitAsync(TimeSpan.Zero, ct))
            return Array.Empty<string>(); // degrade: no recommendations

        try
        {
            return await _http.GetFromJsonAsync<string[]>(
                "recommendations", ct) ?? Array.Empty<string>();
        }
        finally
        {
            Gate.Release();
        }
    }
}
```

Note the `TimeSpan.Zero` wait: the call either gets a slot immediately or degrades. A short wait (say 100 ms) is also reasonable; an unbounded queue just moves the pile-up from threads to the queue.

## Polly Concurrency Limiter

Polly v8 ships this as a concurrency limiter strategy in a resilience pipeline, which is cleaner than hand-rolled semaphores when you already use Polly for retries and circuit breakers:

```csharp
pipeline.AddConcurrencyLimiter(new ConcurrencyLimiterStrategyOptions
{
    PermitLimit = 10,   // max concurrent executions
    QueueLimit = 0      // reject immediately beyond the limit
});
```

Rejected executions raise a `RateLimiterRejectedException`, which the caller can catch and turn into a fallback response.

## Sizing the Compartments

Size each bulkhead from the dependency's real capacity and your latency budget, not from optimism. A useful starting point is Little's Law: concurrency needed ≈ throughput × latency. If a dependency handles 50 requests/second at 200 ms average latency, about 10 concurrent calls saturate it; allowing 100 concurrent calls only adds queueing inside the dependency. Critical dependencies get generous compartments; optional ones (recommendations, analytics) get small ones and a graceful fallback. Also remember connection pools: a bulkhead above the `HttpClient` connection limit just queues at the socket level.

## Key Takeaways

- Bulkheads isolate resources per dependency so one slow dependency cannot exhaust shared threads or connections.
- A `SemaphoreSlim` per dependency, or Polly's concurrency limiter, bounds concurrent calls with fail-fast rejection.
- Pair every bulkhead with a fallback: degrade the optional feature instead of failing the request.
- Size compartments with Little's Law (throughput × latency) and keep them consistent with connection pool limits.
