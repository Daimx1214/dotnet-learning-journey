# Retries With Exponential Backoff and Jitter

Retrying a failed request immediately and repeatedly is a good way to keep a struggling service down. Exponential backoff spaces retries out, and jitter randomises them so clients do not all retry in lockstep.

## Why Fixed Delays Fail: The Thundering Herd

Suppose a service blips for five seconds and 10,000 clients all retry after exactly 1 second, then exactly 2, then exactly 4. Each retry wave hits the recovering service as a synchronised spike, potentially knocking it over again — the thundering herd. The clients are individually well-behaved, but collectively they behave like a DDoS.

## Backoff Plus Full Jitter

Exponential backoff grows the delay ceiling each attempt; **full jitter** picks the actual delay uniformly at random below that ceiling:

```text
ceiling = min(cap, base × 2^attempt)
delay   = random(0, ceiling)
```

With base = 100 ms and cap = 2,000 ms (attempt counting from 1):

| Attempt | Ceiling (ms) | Expected delay (ms) |
| --- | --- | --- |
| 1 | 100 | 50 |
| 2 | 200 | 100 |
| 3 | 400 | 200 |
| 4 | 800 | 400 |
| 5 | 1,600 | 800 |
| 6 | 2,000 (capped) | 1,000 |

The expected delay is half the ceiling because the random draw is uniform on [0, ceiling]. The cap stops delays growing without bound, and a maximum attempt count (often 3–5 total tries) stops retrying forever. Jitter spreads the herd across the whole window instead of a single instant.

## Retry Only What Is Safe

- **Transient failures only**: timeouts, connection resets, 502/503/504. A 400 validation error will fail identically every time.
- **Idempotent operations**: GET/PUT/DELETE are generally safe to repeat. A POST that creates an order is not, unless it carries an idempotency key the server deduplicates on.
- **Respect `Retry-After`**: when a server sends this header (common with 429 and 503), it is telling you exactly when to come back. Honour it instead of your own schedule.
- **Watch the total budget**: retries multiply load and latency. Three attempts across three layers of services is 27 calls at the bottom — set timeouts and attempt limits with the whole chain in mind.

## Polly Retry Options

Polly v8's HTTP retry strategy has backoff and jitter built in:

```csharp
pipeline.AddRetry(new HttpRetryStrategyOptions
{
    MaxRetryAttempts = 3,
    Delay = TimeSpan.FromMilliseconds(100),
    BackoffType = DelayBackoffType.Exponential,
    UseJitter = true
});
```

By default it retries transient HTTP failures and honours `Retry-After` when present.

## Key Takeaways

- Fixed retry delays synchronise clients into a thundering herd; jitter spreads them out.
- Full jitter: delay = random(0, min(cap, base × 2^attempt)).
- Retry only transient failures on idempotent operations, and always honour `Retry-After`.
- Cap both the delay and the attempt count, and remember retries multiply across service layers.
