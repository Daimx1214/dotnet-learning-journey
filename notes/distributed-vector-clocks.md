# Vector Clocks for Ordering Distributed Events

Wall clocks on different machines drift, so timestamps alone cannot reliably tell whether one event caused another. A vector clock solves this by tracking, for every node, how many events that node has produced or seen. Comparing two vectors tells us whether events are causally ordered or truly concurrent.

## How a Vector Clock Works

Each node keeps a vector of counters, one slot per node. Three rules drive it:

1. Before a local event, increment your own slot.
2. Attach the whole vector to every outgoing message.
3. On receiving a message, merge element-wise with `max`, then increment your own slot.

```csharp
public sealed class VectorClock
{
    private readonly int[] _counters;
    private readonly int _nodeId;

    public VectorClock(int nodeCount, int nodeId)
    {
        _counters = new int[nodeCount];
        _nodeId = nodeId;
    }

    public int[] Tick()
    {
        _counters[_nodeId]++;
        return (int[])_counters.Clone();
    }

    public void Merge(int[] received)
    {
        for (int i = 0; i < _counters.Length; i++)
            _counters[i] = Math.Max(_counters[i], received[i]);
        _counters[_nodeId]++;
    }

    public static bool HappensBefore(int[] a, int[] b)
    {
        bool strictlyLess = false;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] > b[i]) return false;
            if (a[i] < b[i]) strictlyLess = true;
        }
        return strictlyLess;
    }
}
```

## Comparing Two Events

Given vectors `A` and `B`:

- `A` happens-before `B` when every slot of `A` is `<=` the matching slot of `B`, and at least one is strictly less.
- If neither happens-before the other, the events are concurrent — neither could have influenced the other, so a conflict-resolution rule (last-writer-wins, merge, siblings) must decide.

This is exactly how systems like Amazon Dynamo-style stores detect conflicting versions of a key: concurrent vectors mean divergent writes that both need to be kept or merged.

## Worked Example

Three nodes: A, B, C. Vectors are written as `[A, B, C]`.

| Step | Event | Vector |
| --- | --- | --- |
| 1 | A writes x=1 | `[1,0,0]` |
| 2 | B writes x=2 (never saw step 1) | `[0,1,0]` |
| 3 | C receives both, merges | `[1,1,1]` |

Compare step 1 `[1,0,0]` with step 2 `[0,1,0]`: slot A says `1 > 0`, slot B says `0 < 1`, so neither happens-before the other — the writes are concurrent and conflict. Step 3 `[1,1,1]` dominates both (`1>=1, 1>=0, 1>=0` and strictly greater somewhere), so it causally supersedes them and resolves the conflict.

## Costs and Limits

- Size grows with the number of nodes: 1,000 nodes means 1,000 counters per message, which is why real systems prune old entries or use dotted version vectors.
- Vector clocks detect concurrency but do not resolve it; the application still needs a merge policy.
- They order causality, not real time: `[5,0,0]` may have happened after `[0,1,0]` on the wall clock.

## Key Takeaways

- Increment your own slot on every event; merge with element-wise `max` on receive.
- `A` happens-before `B` only when every slot of `A` is `<= B` and at least one is strictly less.
- Incomparable vectors mean concurrent events and a real conflict to resolve.
- The price is metadata that grows linearly with the number of nodes.
