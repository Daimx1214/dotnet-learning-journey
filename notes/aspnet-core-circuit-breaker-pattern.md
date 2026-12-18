# The Circuit Breaker Pattern in ASP.NET Core

When a downstream dependency starts failing, continuing to call it wastes threads, adds latency, and can cascade the failure into your own service. A circuit breaker stops calls to a failing dependency for a while, giving it room to recover and letting your service fail fast instead of queueing up doomed requests.

## The Three States

- **Closed** — calls flow normally. The breaker counts failures over a sampling window.
- **Open** — the failure threshold was crossed. Calls are rejected immediately without touching the dependency, for a configured break duration.
- **Half-Open** — after the break duration, a trial call (or a few) is allowed through. If it succeeds, the breaker closes; if it fails, it opens again for another break duration.

The threshold is usually a ratio with a minimum volume, for example: open if at least 50% of calls fail over a 30-second window, with at least 10 calls in that window. The minimum throughput matters — without it, two unlucky failures at low traffic would trip the breaker.

## What Counts as a Failure

You decide. For HTTP calls, typical failures are exceptions (timeouts, connection errors) and 5xx responses. A 404 or a validation 400 is the dependency working correctly, so it should not count. Getting this wrong in either direction hurts: counting client errors opens the breaker for a healthy service, while ignoring timeouts misses the most common real failure mode.

## Fail Fast, Then Fall Back

While the breaker is open, callers get an immediate rejection instead of waiting for a timeout. That speed is the point: a request that would have hung for 30 seconds now returns in milliseconds, freeing the thread. The caller should pair this with a fallback — cached data, a default value, a queued retry later, or a clear "temporarily unavailable" response — rather than showing a raw error.

## Polly v8 in ASP.NET Core

With `Microsoft.Extensions.Http.Resilience`, the breaker is added to a named `HttpClient` pipeline:

```csharp
builder.Services.AddHttpClient("payments")
    .AddResilienceHandler("payments-pipeline", pipeline =>
    {
        pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
        {
            FailureRatio = 0.5,                 // 50% failures...
            MinimumThroughput = 10,             // ...out of at least 10 calls
            SamplingDuration = TimeSpan.FromSeconds(30),
            BreakDuration = TimeSpan.FromSeconds(30)
        });
    });
```

## Not a Retry Substitute

Retries and circuit breakers answer different questions. A retry assumes a failure is transient and tries again; a breaker assumes the dependency is unhealthy and stops trying. Retrying aggressively against a dead dependency makes things worse, which is why the two are combined: a small number of retries inside, and a breaker outside that cuts off traffic when failures persist. Order in the pipeline matters — the breaker should see the final outcome of the retry attempts, not each individual attempt.

## Tuning the Break Duration

Break duration is a trade-off. Too short, and the breaker half-opens constantly, sending probe traffic into a dependency that is still down and flapping between states. Too long, and you keep rejecting calls after the dependency has recovered, turning a brief outage into a longer self-inflicted one. Thirty to sixty seconds is a common starting point for HTTP dependencies; slow-recovering systems (a database failing over) may justify longer.

Also give each dependency its own breaker. One shared breaker means failures in a minor dependency block calls to a healthy critical one, which defeats the isolation the pattern exists to provide. Log or meter state transitions (closed to open, open to half-open) so an open breaker is visible in dashboards rather than a silent mystery.

## Key Takeaways

- Closed counts failures, Open rejects calls immediately for a break duration, Half-Open probes with a trial call.
- Use a failure ratio plus a minimum throughput so low traffic does not trip the breaker on noise.
- Count only real dependency failures (exceptions, timeouts, 5xx), not client errors like 400/404.
- Pair the breaker with a fallback, and combine it with limited retries rather than treating it as a replacement.
