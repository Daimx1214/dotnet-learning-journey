# Hot Partitions

A hot partition is a single partition receiving far more traffic than the rest, because one key or key range is extremely popular. The system may have plenty of total capacity, yet requests to that partition throttle or time out. Celebrity accounts, viral posts, and "today" date keys are classic causes.

## How It Works

- Partitioned stores cap throughput per partition, for both reads and writes.
- If one partition key attracts a disproportionate share of traffic, that cap becomes the system's ceiling.
- Adding more partitions does not help, because all traffic for the hot key still lands in one place.
- Mitigation one: write sharding, splitting a hot key into sub-keys with a random suffix and merging on read.
- Mitigation two: caching hot reads at the edge or in memory so the partition sees fewer requests.
- Mitigation three: choose a higher-cardinality partition key so load spreads naturally.
- Adaptive capacity features in some managed stores rebalance throughput, but they have limits and lag.

## Worked Example

Suppose each partition allows 1,000 writes per second, and one celebrity post receives 8,000 likes per second, all keyed by that post's id.

- The hot partition is overloaded by a factor of `8,000 / 1,000 = 8`, so most writes throttle despite idle partitions elsewhere.
- Minimum split needed: `ceil(8,000 / 1,000) = 8` sub-keys.
- Split the counter into 10 sub-keys, `postId#0` to `postId#9`, choosing one at random per write.
- Each sub-key now receives about `8,000 / 10 = 800` writes per second, under the 1,000 cap.
- Reading the like count means summing the 10 sub-counters, a small fan-out cost.
- The trade-off is clear: writes scale, reads do slightly more work, and the count may be briefly approximate if read from replicas.

## Code Sketch

```csharp
public static string SubKey(string postId, int shards) =>
    $"{postId}#{Random.Shared.Next(shards)}";

// Write: increment counter at SubKey(postId, 10), spreading the load.
// Read: fetch postId#0 .. postId#9 and sum them for the total count.
public static long Total(IEnumerable<long> subCounts) => subCounts.Sum();
```

- Random suffixes help writes but hurt ordered scans and exact per-key queries.
- Caching fixes hot reads, not hot writes; know which one you have.
- Monitor per-partition throughput, not just totals, or hotspots stay invisible.

## Key Takeaways

- A hot partition caps your whole system at one partition's limit.
- Skew comes from key popularity, so partition-key choice is a load-balancing decision.
- Write sharding with sub-keys trades a little read fan-out for large write headroom.
