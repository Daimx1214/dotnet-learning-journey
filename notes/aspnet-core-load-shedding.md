# Load Shedding in ASP.NET Core

When demand exceeds capacity, a service has two choices: queue everything and get slower and slower until it collapses, or deliberately reject some requests early so the rest succeed. Load shedding is the second choice — dropping excess load on purpose to protect the work you can actually complete.

## Why Queueing Everything Fails

An unbounded queue feels fair, but under overload it guarantees failure. Requests wait longer than their client timeouts, so clients disconnect or retry, adding even more load. The server burns CPU processing requests whose callers have already given up. Latency climbs, throughput falls, and eventually the service is effectively down for everyone instead of degraded for some. Rejecting early breaks this spiral: a fast "no" is cheaper than a slow timeout, and the client can retry later or fall back.

## Rejecting With 429 and 503

Two status codes cover most shedding:

- **503 Service Unavailable** — the server is overloaded or temporarily unable to handle the request.
- **429 Too Many Requests** — the client has exceeded a rate limit.

Both should carry a `Retry-After` header telling the client when to try again, and well-behaved clients back off with jitter rather than retrying instantly. Shedding decisions should be made as early as possible — at the edge or at the start of the pipeline — before expensive work like database queries has been spent on a request you are going to drop.

## Concurrency Limits as the Trigger

The simplest shedding trigger is a concurrency limit: if more than N requests are already in flight, reject new ones. Concurrency is a better signal than raw request rate because it reflects how much work is actually piling up; slow dependencies raise concurrency naturally. Queue limits should be small or zero — a short queue absorbs brief bursts, but a long queue is just slow rejection with extra latency.

ASP.NET Core's built-in rate limiter includes a concurrency limiter:

```csharp
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status503ServiceUnavailable;
    options.AddConcurrencyLimiter("shed", limiter =>
    {
        limiter.PermitLimit = 100; // max in-flight requests
        limiter.QueueLimit = 0;    // shed immediately beyond that
    });
});

// app.UseRateLimiter(); and [EnableRateLimiting("shed")] on endpoints
```

## Priority Shedding

Not all requests are equal. Under overload, shed the least valuable work first: background reports, recommendations, and analytics before checkout and login; free-tier traffic before paid; retries before first attempts (a retry has already consumed resources once). Tagging requests with a priority and applying separate limits per class keeps the core product alive while optional features degrade. Shedding should also be observable — log and meter every rejection so overload is visible instead of silent.

## Shedding vs Rate Limiting

Rate limiting and load shedding look similar but answer different questions. Rate limiting is per client: it enforces fairness and protects against one abusive or buggy caller, usually with a fixed quota. Load shedding is about total system capacity: even if every client is within its quota, the sum can exceed what the service can handle, and something must be dropped. Mature systems run both — per-client limits at the edge, concurrency-based shedding inside.

Adaptive limits go one step further: instead of a fixed concurrency number, the limit adjusts based on observed latency, shrinking when responses slow down and growing when they are fast (the approach behind Netflix's concurrency-limits library). This avoids hand-tuning a magic number that is wrong the moment hardware or traffic mix changes.

## Key Takeaways

- Under overload, queueing everything collapses the service; rejecting some requests early keeps the rest healthy.
- Shed with 429/503 plus `Retry-After`, and decide as early in the pipeline as possible.
- Concurrency limits are a natural trigger; keep queues short or zero.
- Shed low-priority work first, and meter rejections so overload is never invisible.
