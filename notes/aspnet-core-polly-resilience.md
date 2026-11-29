# ASP.NET Core Resilience with Polly v8

Polly v8 replaced the old per-strategy fluent builders with a single composable primitive: the `ResiliencePipeline`. Strategies (retry, circuit breaker, timeout, fallback, hedging) are added to one pipeline and executed in the order they are added — outermost first.

## Building a Pipeline

```csharp
using Polly;
using Polly.Retry;

var pipeline = new ResiliencePipelineBuilder<HttpResponseMessage>()
    .AddRetry(new RetryStrategyOptions<HttpResponseMessage>
    {
        MaxRetryAttempts = 3,
        Delay = TimeSpan.FromSeconds(2),
        BackoffType = DelayBackoffType.Exponential,
        UseJitter = true,
        ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
            .Handle<HttpRequestException>()
            .HandleResult(r => (int)r.StatusCode >= 500)
    })
    .AddTimeout(TimeSpan.FromSeconds(10))
    .Build();

HttpResponseMessage response = await pipeline.ExecuteAsync(
    async token => await httpClient.GetAsync("https://api.example.com/data", token));
```

Order matters: retry is added first, so it wraps the timeout — each attempt gets its own 10-second timeout. Reverse the order and the timeout wraps all retries together, so three attempts share one 10-second budget.

## Retry with Backoff and Jitter

Exponential backoff (`2s, 4s, 8s`) spreads load after an outage, but if every client retries on the same schedule they still stampede together. Jitter randomizes each delay so retries spread out:

```csharp
Delay = TimeSpan.FromSeconds(1),
BackoffType = DelayBackoffType.Exponential,
UseJitter = true, // delay becomes a random value up to the computed backoff
```

A good default is 3 attempts with exponential backoff starting at 1–2 seconds, plus jitter. Retry only transient failures: network errors, timeouts, 5xx, and 429 (with `Retry-After` respected, below). Never retry 4xx client errors — the same request will fail the same way.

## Circuit Breaker

When a downstream service is down, retrying every call wastes time and hammers a sick service. The circuit breaker stops trying for a while:

```csharp
.AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
{
    FailureRatio = 0.5,              // open if >= 50% of calls fail
    MinimumThroughput = 10,          // ...over at least 10 calls
    BreakDuration = TimeSpan.FromSeconds(30),
    ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
        .Handle<HttpRequestException>()
        .HandleResult(r => (int)r.StatusCode >= 500)
})
```

States: closed (calls flow), open (calls fail immediately with `BrokenCircuitException` for `BreakDuration`), half-open (one trial call is allowed; success closes the circuit, failure re-opens it). The breaker belongs around calls to one specific dependency — never share one breaker across unrelated services.

## Timeout, Fallback, and Hedging

```csharp
var pipeline = new ResiliencePipelineBuilder<string>()
    .AddTimeout(TimeSpan.FromSeconds(5))                 // per-attempt timeout
    .AddFallback(new FallbackStrategyOptions<string>
    {
        FallbackAction = _ => Outcome.FromResult("cached-value")
    })
    .Build();
```

- **Timeout** cancels the attempt after the limit; combine a short per-attempt timeout with a longer overall timeout by adding two timeout strategies.
- **Fallback** returns a default (stale cache, empty list, feature-off) instead of throwing. Only use it where a degraded answer is genuinely acceptable.
- **Hedging** fires a second parallel attempt after a delay if the first has not finished — useful for high-percentile latency on idempotent GETs, wasteful for anything with side effects.

## Wiring into HttpClient

The Microsoft extension registers Polly for a named/typed client:

```csharp
builder.Services.AddHttpClient<WeatherService>()
    .AddResilienceHandler("weather", builder =>
    {
        builder.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true
        });
        builder.AddTimeout(TimeSpan.FromSeconds(10));
    });
```

`AddResilienceHandler` attaches the pipeline as a delegating handler, so every call through that client is protected without touching the service code. One handler per client, named per dependency, so a slow weather API never shares a breaker with a payments API.

## Handling Retry-After

A 429 response often carries a `Retry-After` header telling you exactly how long to wait. Respect it instead of guessing:

```csharp
DelayGenerator = args =>
{
    if (args.Outcome.Result is { } response &&
        response.Headers.RetryAfter?.Delta is { } retryAfter)
    {
        return new ValueTask<TimeSpan?>(retryAfter);
    }
    return new ValueTask<TimeSpan?>(TimeSpan.FromSeconds(2));
};
```

Ignoring `Retry-After` and retrying immediately is how clients get rate-limited harder or banned.

## When NOT to Retry

- Non-idempotent operations: `POST /payments` retried blindly can charge twice. Retry only with an idempotency key the server honours.
- 4xx responses (except 408/429): the request itself is wrong; retrying will not fix it.
- Validation failures, auth failures (401/403): the credentials or payload are the problem.
- Inside a database transaction: retrying the HTTP call does not rewind the transaction.

## Key Takeaways

- Polly v8 pipelines compose strategies in add order; retry should wrap the per-attempt timeout, not the other way round.
- Retry only transient failures (network errors, 5xx, 429) with exponential backoff plus jitter.
- The circuit breaker stops calling a failing dependency for a break duration instead of hammering it.
- `AddResilienceHandler` attaches a named pipeline to an `HttpClient` without touching service code.
- Respect `Retry-After` on 429s, and never retry non-idempotent POSTs without an idempotency key.
