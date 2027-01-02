# Hash vs Range Partitioning

Partitioning decides which node owns which keys. Hash partitioning sends a key to a partition by hashing it, spreading load evenly but destroying key order. Range partitioning assigns contiguous key ranges to partitions, preserving order for scans but risking hotspots when new keys cluster at one end of the range.

## How It Works

- Hash partitioning: compute `hash(key) mod N` or use consistent hashing; similar keys land on unrelated partitions.
- It balances load well when keys are varied, and point lookups stay single-partition.
- Range scans under hashing must query every partition and merge, since neighbours are scattered.
- Range partitioning: each partition owns an interval such as keys 1-25, 26-50, and so on.
- Ordered scans and range queries touch only the partitions overlapping the range.
- Sequential keys, like timestamps or auto-increment ids, make all new writes hit the last range partition.
- Many systems combine both: hash by one field to spread load, keep range order inside each partition.

## Worked Example

Keys 1 to 100 are split across 4 partitions. Range partitioning gives intervals of `100 / 4 = 25` keys each: 1-25, 26-50, 51-75, 76-100.

- A range query for keys 30 to 40 touches exactly 1 range partition, the 26-50 interval.
- Under hash partitioning, those same keys are scattered, so the query must touch all 4 partitions and merge results.
- Now consider writes: new keys arrive in increasing order at 1,000 writes per second.
- With range partitioning, all 1,000 writes per second land on the last partition, a hotspot.
- With hash partitioning, writes spread roughly evenly, about `1,000 / 4 = 250` writes per second per partition.
- Neither scheme wins everywhere: range wins scans, hash wins write spread for sequential keys.

## Code Sketch

```csharp
public static int HashPartition(string key, int partitions) =>
    (key.GetHashCode() & int.MaxValue) % partitions;

public static int RangePartition(long key, long rangeSize) =>
    (int)(key / rangeSize);

// HashPartition spreads sequential ids; RangePartition(35, 25) -> 1,
// so keys 30..40 all resolve to the same range partition for scans.
```

- `string.GetHashCode` is not stable across processes in .NET; use a fixed hash function for routing.
- Range partitions need splitting and rebalancing as data grows unevenly.
- Hash partitioning makes "give me the latest 100" queries expensive without a secondary index.

## Key Takeaways

- Hash partitioning optimizes load balance and point lookups, at the cost of range scans.
- Range partitioning optimizes ordered scans, at the risk of hotspots on sequential keys.
- Match the scheme to your dominant query pattern, or combine both deliberately.
