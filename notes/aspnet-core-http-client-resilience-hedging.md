# HttpClient Resilience and Hedging in ASP.NET Core (Polly v8)

## What Hedging Is

Hedging means firing a second (or third) request to the same endpoint in parallel when the first one is slow, and taking whichever response arrives first. Unlike a retry, which waits for failure before trying again, hedging overlaps attempts in time, so it trades extra load on the downstream service for lower tail latency.

## AddStandardHedgingHandler

Polly v8 ships a ready-made hedging handler for `HttpClient`. Register it on a named or typed client:

```csharp
builder.Services.AddHttpClient<WeatherClient>(client =>
{
    client.BaseAddress = new Uri("https://api.example.com/");
})
.AddStandardHedgingHandler();
```

The default hedging handler waits 2 seconds before launching a hedged attempt and allows up to 5 attempts in total (the original plus 4 hedged attempts). Both values are configurable through `HttpStandardHedgingOptions`.

## AddStandardResilienceHandler

When you want hedging together with retry and a circuit breaker, use the combined standard resilience handler:

```csharp
builder.Services.AddHttpClient<WeatherClient>(client =>
{
    client.BaseAddress = new Uri("https://api.example.com/");
})
.AddStandardResilienceHandler();
```

This adds, in pipeline order, a total-timeout strategy, a retry strategy, a circuit breaker, an attempt-timeout strategy, and a rate limiter. Note the standard resilience handler does **not** enable hedging by default — you add hedging explicitly:

```csharp
builder.Services.AddHttpClient<WeatherClient>()
    .AddStandardResilienceHandler(options =>
    {
        options.Hedging.MaxHedgedAttempts = 2;
        options.Hedging.Delay = TimeSpan.FromSeconds(1);
    });
```

## When Hedging Helps

Hedging helps when the downstream service has high tail latency but plenty of spare capacity — for example, a service where 99% of calls take 100 ms but 1% take 10 seconds because of an unlucky GC pause or a slow replica. A hedged attempt routed to a different server or connection can return in 100 ms, cutting the p99 dramatically. It also helps when a single slow replica is the problem, since the hedged attempt usually lands elsewhere.

## When Hedging Hurts

Hedging hurts when the downstream service is the bottleneck. Every hedged attempt is extra work for an already struggling service, so under load hedging can turn a slowdown into an outage — a retry storm by another name. It also hurts when the extra attempts are expensive (large payloads, billed per call) or when the endpoint is slow for everyone rather than slow on one replica.

## Idempotency Warning

Hedging is only safe for **idempotent** operations. A hedged GET is harmless; a hedged POST that creates an order can create it twice, because both attempts may reach the server and both may succeed — the client just keeps the first response. Never hedge a non-idempotent write. If the operation is not idempotent, use retry with an idempotency key instead, or do not add resilience at all.

## Delay and Max Attempts

Two knobs control the trade-off. The **delay** is how long the first attempt gets before a hedged attempt starts: too short and you duplicate almost every call; too long and hedging never fires in time to help. A good starting point is around the p95 latency of the endpoint. **Max hedged attempts** caps the total parallelism: 1 extra attempt is usually enough; more than 2 is rarely worth the added load. Configure both explicitly rather than accepting defaults blindly:

```csharp
options.Hedging.Delay = TimeSpan.FromMilliseconds(500);
options.Hedging.MaxHedgedAttempts = 1;
```

## Hedging vs Retry vs Circuit Breaker

- **Retry** re-issues a failed request after a delay. Best for transient failures (a 503, a dropped connection). It adds latency when the service is merely slow, not failing.
- **Hedging** overlaps a duplicate request while the first is still running. Best for tail latency, not for outright failure.
- **Circuit breaker** stops calling a failing service for a while. Best for protecting both sides during a sustained outage, and it is the only one of the three that reduces load on the downstream service.

A typical resilient pipeline combines all three: hedging for slow calls, retry for transient failures, and a circuit breaker to stop hammering a dead service.

## Key Takeaways

- Hedging races a duplicate request against a slow one and keeps whichever finishes first, trading load for lower tail latency.
- `AddStandardHedgingHandler` is the quick route; `AddStandardResilienceHandler` combines hedging with retry, circuit breaker, and timeouts.
- Hedge only when the downstream service has spare capacity and the problem is tail latency, not overload.
- Never hedge a non-idempotent write: a duplicate POST can execute twice.
- Tune the hedging delay near the endpoint's p95 latency and keep max hedged attempts small (usually 1).
