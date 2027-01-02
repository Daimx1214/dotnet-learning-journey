# Eventual Consistency

Eventual consistency is a replication model where replicas may temporarily disagree, but if writes stop, all replicas converge to the same value. It trades immediate freshness for availability and low latency, especially across regions. The hard parts are deciding which write wins during convergence and being honest with readers about staleness.

## How It Works

- A write is accepted by one or some replicas and propagated to the rest asynchronously.
- Reads may hit a replica that has not received the latest write yet, so they can return stale data.
- Convergence needs a conflict rule, such as last-writer-wins by timestamp, version vectors, or CRDT merge logic.
- Anti-entropy processes compare replicas in the background and repair differences.
- Read repair fixes a stale replica when a read notices it disagrees with others.
- Quorum settings tune the trade-off: with N replicas, write quorum W and read quorum R, `W + R > N` guarantees overlap.
- Even with quorums, concurrent writes and failures can still produce conflicts to resolve.

## Worked Example

A key is replicated to N = 3 nodes. Choose W = 2 and R = 2.

- `W + R = 4`, and `4 > 3`, so every read quorum overlaps every write quorum in at least one node.
- A write of version 5 lands on nodes A and B; node C still holds version 3.
- A read contacting B and C sees versions 5 and 3, returns version 5, and can repair C.
- Without quorums, a read hitting only C returns stale version 3 until propagation catches up.
- If replication lag is 2 seconds and writes arrive at 100 per second, up to `100 x 2 = 200` writes may be missing from a lagging replica at any moment.
- Once writes stop and anti-entropy runs, all three nodes settle on version 5.

"Eventually" therefore has a measurable window, and applications should be designed for it.

## Code Sketch

```csharp
public sealed record VersionedValue(long Version, string Value);

public static VersionedValue Merge(VersionedValue a, VersionedValue b) =>
    a.Version >= b.Version ? a : b;   // last-writer-wins by version

// Merge(v5, v3) -> v5 on every replica, so all replicas converge.
// Read repair: after a quorum read, write the winner back to stale nodes.
```

- Last-writer-wins can silently discard a concurrent update; the loser is gone, not merged.
- Clock skew makes timestamp-based winners arbitrary unless hybrid logical clocks are used.
- Users notice read-your-own-write violations, so session guarantees are often added on top.

## Key Takeaways

- Eventual consistency promises convergence, not freshness at any given moment.
- Quorums with `W + R > N` narrow the staleness window but do not remove conflicts.
- The conflict-resolution rule is where data loss hides; choose it deliberately.
