# The Token Bucket Algorithm

The token bucket is a rate-limiting algorithm that allows short bursts while enforcing a long-term average rate. Imagine a bucket that holds up to N tokens. Tokens are added at a steady refill rate, and each request must take a token to proceed. If the bucket is empty, the request is rejected or made to wait.

## How It Works

Two parameters define the behaviour: the bucket capacity (maximum burst size) and the refill rate (sustained throughput). For example, a capacity of 100 with a refill of 10 tokens per second allows a client to fire 100 requests instantly, but after that burst it is limited to 10 requests per second until the bucket refills — a full refill from empty takes 100 / 10 = 10 seconds.

This is friendlier than a fixed-window counter, which can allow double the intended rate across a window boundary (100 requests at the end of one minute plus 100 at the start of the next). The token bucket smooths traffic while still tolerating legitimate bursts, which is why it is used by many APIs and by .NET's built-in rate limiter.

## A Simple Implementation

Instead of a background timer adding tokens, compute the refill lazily from elapsed time whenever a request arrives:

```csharp
public sealed class TokenBucket
{
    private readonly double _capacity;
    private readonly double _refillPerSecond;
    private double _tokens;
    private DateTimeOffset _lastRefill;
    private readonly object _lock = new();

    public TokenBucket(double capacity, double refillPerSecond)
    {
        _capacity = capacity;
        _refillPerSecond = refillPerSecond;
        _tokens = capacity; // start full, allowing an initial burst
        _lastRefill = DateTimeOffset.UtcNow;
    }

    public bool TryConsume(double cost = 1)
    {
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;
            double elapsed = (now - _lastRefill).TotalSeconds;
            _tokens = Math.Min(_capacity, _tokens + elapsed * _refillPerSecond);
            _lastRefill = now;

            if (_tokens < cost) return false;
            _tokens -= cost;
            return true;
        }
    }
}
```

The `cost` parameter lets expensive operations consume more than one token, so a heavy report endpoint can be limited more strictly than a cheap health check within the same bucket.

## Token Bucket in ASP.NET Core

.NET's `System.Threading.RateLimiting` includes a token bucket limiter, wired into ASP.NET Core through the rate-limiting middleware:

```csharp
builder.Services.AddRateLimiter(options =>
{
    options.AddTokenBucketLimiter("api", limiter =>
    {
        limiter.TokenLimit = 100;              // bucket capacity
        limiter.TokensPerPeriod = 10;          // refill amount
        limiter.ReplenishmentPeriod = TimeSpan.FromSeconds(1);
        limiter.QueueLimit = 0;                // reject instead of queueing
    });
});
```

Here the bucket refills in discrete periods (10 tokens each second) rather than continuously, which is close enough in practice and cheaper to implement.

## Choosing Parameters and Caveats

Set the refill rate to the sustained load your system can handle, and the capacity to the burst you are willing to absorb. Remember that an in-memory bucket only limits per instance: with 4 replicas behind a load balancer, the effective limit is roughly 4x unless you coordinate through a shared store such as Redis, or partition the limit by client at a gateway. Also decide what rejected clients see — HTTP 429 with a `Retry-After` header is the convention, and the wait time can be estimated as `(cost - tokens) / refillRate` seconds.

## Key Takeaways

- A token bucket enforces an average rate while permitting controlled bursts.
- Capacity sets the maximum burst; refill rate sets sustained throughput.
- Lazy refill from elapsed time avoids background timers.
- In-memory buckets are per instance — coordinate via Redis or a gateway for global limits.
