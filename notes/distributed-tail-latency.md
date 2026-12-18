# Tail Latency and Fan-Out

Average latency hides the users who suffer. Percentiles describe them
properly: p50 is the median request, p99 is the latency that the slowest 1%
of requests exceed. A service with p50 = 20 ms and p99 = 800 ms feels fast
in a demo and sluggish to the one user in a hundred who hits the tail — and
at scale, the tail stops being rare.

## The Tail at Scale

The problem compounds when one user request fans out to many backend calls
in parallel and must wait for all of them. Suppose each call is "slow" (past
its p99) with probability 1%, independently. With 100 parallel calls, the
probability that at least one is slow is:

```
P(at least one slow) = 1 - P(none slow)
                     = 1 - 0.99^100
                     ≈ 1 - 0.366
                     ≈ 0.634  →  63.4%
```

So a page assembled from 100 services each with a healthy-looking p99
behaves at tail latency for almost two-thirds of users. The median user
experiences the p99 of the system. This is why large systems obsess over
p99 and p99.9 rather than averages: fan-out turns rare events into the
common case.

## Where Tail Latency Comes From

- Garbage-collection pauses and other stop-the-world moments.
- Queueing behind a slow request on a shared thread or connection pool.
- Retries and timeouts stacking on an already-struggling dependency.
- Resource contention: CPU throttling, noisy neighbours, disk flushes.
- Rare code paths: cache misses, cold starts, leader elections.

## Mitigations

**Hedged requests.** If a call has not returned by, say, its p95, send a
second copy to another replica and take whichever answers first, cancelling
the loser. This trades a small amount of extra load for cutting the tail
sharply — effective when replicas are independent.

**Timeouts and deadlines.** Every call gets a timeout well below the overall
request budget, and the remaining deadline propagates downstream so work
stops when the caller has already given up. A timeout converts an unbounded
tail into a bounded error you can handle (serve stale data, degrade the
feature).

**Reduce fan-out.** Batch calls, cache aggressively, precompute aggregates,
or move the join into one service. Going from 100 calls to 10 drops the
at-least-one-slow probability from 63.4% to about 9.6% (1 - 0.99^10).

**Don't wait for everything.** Render the page with the parts that arrived;
load slow panels asynchronously. The slowest dependency should not gate
the whole response.

## Key Takeaways

- Report and budget p99/p99.9, not averages — users feel the tail.
- Fan-out multiplies tail probability: 100 calls at 1% slow each means
  ~63.4% of requests hit a slow call.
- Hedged requests, tight timeouts with propagated deadlines, and reduced
  fan-out are the standard defences.
- Design so the slowest dependency degrades gracefully instead of blocking.
