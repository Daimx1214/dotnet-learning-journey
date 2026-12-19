# The Leaky Bucket Algorithm

The leaky bucket is a rate-limiting and traffic-shaping algorithm
built on a simple image: requests pour into a bucket, and the bucket
leaks at a constant rate. No matter how bursty the inflow is, the
outflow is smooth. It is a close cousin of the token bucket covered
elsewhere in this repo, but the behaviour it produces is different
in an important way.

## Two Ways to Read the Bucket

- **As a queue (traffic shaping):** requests wait in the bucket and
  are released downstream at exactly the leak rate. A burst is
  delayed, not passed through. If the bucket is full when a request
  arrives, the request is dropped or rejected.
- **As a meter (rate limiting):** each request adds "water" to the
  bucket, which drains at the leak rate. A request is admitted only
  if it fits without overflowing. This variant is mathematically
  very close to a token bucket with the level inverted — water
  level here plays the role of spent tokens there.

The queue interpretation is where leaky bucket truly differs from
token bucket, so it is the one worth remembering.

## Leaky Bucket vs Token Bucket

| | Token bucket | Leaky bucket (queue) |
| --- | --- | --- |
| Burst behaviour | Saved tokens let a burst pass instantly | Burst waits; outflow stays constant |
| Downstream sees | Spikes up to bucket capacity | A steady, smoothed stream |
| Typical use | API rate limits that tolerate bursts | Shaping traffic to a fixed-rate link or downstream |

Crisp version: a token bucket limits the **average** rate while
allowing bursts through; a leaky bucket enforces the **instantaneous**
output rate and absorbs bursts as delay (or drops).

## Worked Example

Bucket capacity 10, leak rate 2 requests per second:

```text
t = 0s : burst of 14 arrives -> 10 accepted into bucket, 4 rejected
t = 3s : 3 x 2 = 6 have leaked out, level is 10 - 6 = 4
         8 more arrive -> 6 fit (level back to 10), 2 rejected
t = 8s : 5 more seconds drain 5 x 2 = 10, level is 0
         3 arrive -> all 3 accepted, level 3
```

Totals: 25 requests attempted, 19 accepted, 6 rejected. Note the
downstream never saw more than 2 requests in any second, even
though 14 arrived at once — that smoothing is the point. The cost
is latency: the last request accepted at t = 0 waits about
10 / 2 = 5 seconds before leaking out.

## Implementation Sketch

Like the token bucket, compute the drain lazily from elapsed time
instead of running a background timer:

```csharp
public sealed class LeakyBucket
{
    private readonly double _capacity;
    private readonly double _leakPerSecond;
    private double _level;
    private DateTimeOffset _lastDrain;
    private readonly object _lock = new();

    public LeakyBucket(double capacity, double leakPerSecond)
    {
        _capacity = capacity;
        _leakPerSecond = leakPerSecond;
        _lastDrain = DateTimeOffset.UtcNow;
    }

    public bool TryAdd(double amount = 1)
    {
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;
            double elapsed = (now - _lastDrain).TotalSeconds;
            _level = Math.Max(0, _level - elapsed * _leakPerSecond);
            _lastDrain = now;

            if (_level + amount > _capacity)
                return false; // bucket full: reject

            _level += amount;
            return true;
        }
    }
}
```

A runnable version with a deterministic manual clock is in
`examples/LeakyBucketExamples.cs`.

## Key Takeaways

- A leaky bucket releases work at a constant rate; bursts are
  queued and smoothed, or rejected when the bucket is full.
- Token bucket allows bursts through instantly up to capacity;
  leaky bucket never lets outflow exceed the leak rate.
- As a pure meter, leaky bucket is nearly the token bucket inverted;
  as a queue, it trades latency for a perfectly smooth output.
- Implement the drain lazily from elapsed time — no background timer
  needed.
