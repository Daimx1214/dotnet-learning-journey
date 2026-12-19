# Backpressure in Distributed Systems

Backpressure is what happens when a producer creates work faster than a consumer can process it, and the system pushes back instead of silently piling up work. Without it, the gap between production and consumption rate turns into growing queues, growing memory, growing latency, and eventually an out-of-memory crash or timeouts so old the work is worthless by the time it runs.

## The Core Problem

If items arrive at 1,000 per second and are processed at 800 per second, an unbounded queue grows by 200 items every second, forever. Latency grows with queue length, so responses get slower exactly when the system is busiest, which often triggers client retries that add even more load. The queue does not solve the mismatch; it just hides it until it fails all at once.

## Bounded Queues Force a Decision

The standard fix is a bounded queue: a fixed capacity that, when full, forces an explicit strategy instead of unlimited buffering.

| Strategy | Behaviour when full | Fits when |
| --- | --- | --- |
| Block | Producer waits until space frees up | Producer can slow down; nothing may be lost |
| Drop newest | Reject incoming items | Fresh data matters less than keeping up (metrics, telemetry) |
| Drop oldest | Evict stale queued items | Only the latest value matters (prices, sensor readings) |
| Sample | Accept a fraction of items | Statistical view is enough (logging, tracing) |
| Fail fast | Return an error (e.g. HTTP 429/503) | Caller can retry later or shed load itself |

In .NET, `System.Threading.Channels` gives bounded channels with exactly these choices via `BoundedChannelFullMode` (`Wait`, `DropNewest`, `DropOldest`, `DropWrite`):

```csharp
var channel = Channel.CreateBounded<Job>(new BoundedChannelOptions(capacity: 1000)
{
    FullMode = BoundedChannelFullMode.Wait // producer awaits when full
});
await channel.Writer.WriteAsync(job); // slows down instead of growing memory
```

Blocking is the purest form of backpressure: the slowdown propagates upstream to whoever is generating work, which is exactly where it needs to be felt.

## Backpressure in Protocols You Already Use

TCP has flow control built in: the receiver advertises a window of how many bytes it is willing to buffer, and the sender must not exceed it. As the receiving application reads slowly, the window shrinks and the sender is throttled automatically — backpressure at the transport layer, with no application code involved.

HTTP/2 does the same per stream and per connection with flow-control windows: a receiver grants `WINDOW_UPDATE` credits as it consumes data, and a sender that runs out of credit must pause that stream. This matters because many streams share one connection; without per-stream windows, one slow consumer could force the sender to buffer unboundedly or block every other stream.

## Demand Signalling in Reactive Streams

Reactive Streams (the model behind Rx and libraries such as Project Reactor) makes demand explicit in the API: a subscriber tells the publisher how many items it can accept with `request(n)`, and the publisher must not send more than requested. The consumer, who knows its own capacity, controls the rate. This is the same idea as a bounded queue with blocking, expressed as a protocol instead of a buffer: capacity information flows backwards, opposite to the data.

Message brokers apply it too: Kafka consumers pull at their own pace (the broker never pushes faster than the consumer fetches), while RabbitMQ uses prefetch limits to cap unacknowledged messages per consumer.

## Designing With Backpressure

- Put bounds on every queue, buffer, and connection pool; an unbounded one is a future outage with a delay fuse.
- Decide the full-queue strategy per data type, not globally: payments block or fail fast, metrics drop.
- Propagate the signal end to end. If the database is the bottleneck but the API keeps accepting requests at full speed, backpressure has to reach the API layer (rate limiting, 429s, load shedding) or the queues in between just move the pile-up.
- Watch queue depth and wait time as first-class metrics; rising queue age is an earlier warning than errors.
- Beware retries without backoff and jitter: they turn backpressure into a retry storm that keeps the consumer saturated.

## Load Shedding at the Edge

When backpressure reaches the system's edge, the honest response is load shedding: reject some requests quickly (HTTP 429 or 503, ideally with a `Retry-After` hint) so the requests you do accept complete within their deadlines. This feels counter-intuitive — deliberately failing requests to improve reliability — but a fast rejection is cheaper for everyone than a request that queues for 30 seconds and then times out, having consumed resources the whole time. Prioritise shedding by value where possible: health checks and critical writes last, expensive reports and background exports first.

## Key Takeaways

- When producers outrun consumers, something must give: block, drop, sample, or fail fast — unbounded queues only postpone the failure.
- Bounded queues make the strategy explicit and keep memory and latency predictable.
- TCP windows, HTTP/2 flow control, Kafka's pull model, and Reactive Streams' `request(n)` are all the same idea at different layers.
- Backpressure only works if the signal propagates all the way back to the source of the load.
