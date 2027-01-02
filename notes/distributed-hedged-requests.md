# Hedged Requests and Tail Latency

A hedged request sends a duplicate of a slow request to a second replica after a short delay, and uses whichever response arrives first. It trades a small amount of extra load for a large cut in tail latency, which is dominated by rare slow responses.

## How It Works

- Send the request to one replica and start a timer set near a high percentile, such as the p80–p95 latency.
- If no response arrives before the timer fires, send the same request to a different replica.
- Accept the first successful response and cancel (or ignore) the other attempt.
- Only hedge idempotent or read-only operations, or operations protected by idempotency keys.
- Cap hedging (for example, a small percentage of requests) so a slowdown does not turn into a self-inflicted overload.

## Worked Example

- A read API has p95 latency of `400 ms`: `5%` of requests take longer than 400 ms.
- Hedge after the p95 point, sending a second attempt to an independent replica.
- Probability that both attempts exceed 400 ms, assuming independence: `0.05 x 0.05 = 0.0025`, i.e. `0.25%` — so what was the p95 boundary becomes roughly the p99.75 boundary.
- At the p99 level (`1%` slower than the threshold), both attempts exceeding it has probability `0.01 x 0.01 = 0.0001`, i.e. `0.01%`.
- Cost: if the hedge delay is set where `20%` of requests are still outstanding, a service at `1000` requests/second sends about `1000 x 0.20 = 200` extra hedge requests/second, a 20% load increase.

## Code Sketch

```csharp
public static async Task<T> HedgedAsync<T>(
    Func<CancellationToken, Task<T>> operation,
    TimeSpan hedgeDelay,
    CancellationToken ct = default)
{
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    Task<T> first = operation(cts.Token);

    Task completed = await Task.WhenAny(first, Task.Delay(hedgeDelay, ct));
    if (completed == first)
        return await first;

    Task<T> second = operation(cts.Token);
    Task<T> winner = await Task.WhenAny(first, second);
    cts.Cancel(); // stop the loser where cancellation is honoured
    return await winner;
}
```

- If slowness is systemic (all replicas overloaded), hedging adds load exactly when the system can least afford it; use a hedge budget.
- Cancellation only helps if downstream work actually stops; otherwise the duplicate still consumes full resources.
- Hedging writes without idempotency keys can apply the same change twice.

## Key Takeaways

- Hedging converts tail latency into a bounded amount of extra load.
- The maths works because two independent slow responses are far rarer than one.
- Set the hedge delay from measured percentiles and cap total hedged traffic.
