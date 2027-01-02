# The Split-Brain Problem

Split brain occurs when a network partition divides a clustered system into two or more groups that cannot communicate, and more than one group believes it is in charge. Both sides accept writes independently, and when the partition heals their data has diverged and may be impossible to merge cleanly.

## How It Works

- A partition (failed switch, network cut, asymmetric routing) stops nodes on each side from seeing each other.
- Each side may conclude the other side is dead and promote itself to leader or primary.
- Clients connected to different sides write conflicting data to both.
- Prevention relies on quorum: only a side holding a majority of nodes may accept writes or elect a leader.
- Fencing (forcibly stopping or isolating the old primary, e.g. via power control or revoking its storage access) stops a partitioned node from continuing to write.
- On healing, divergent writes need reconciliation rules, such as last-writer-wins or application-level merging, which can lose data.

## Worked Example

- A `5`-node cluster requires a quorum of `floor(5 / 2) + 1 = 3` nodes to elect a leader and accept writes; it tolerates `floor((5 - 1) / 2) = 2` node failures.
- For comparison, a `3`-node cluster needs a quorum of `2` and tolerates `1` failure, and a `7`-node cluster needs `4` and tolerates `3`.
- If the 5 nodes partition into groups of `3` and `2`, only the group of 3 has quorum and may write; the group of 2 must refuse writes, trading availability for consistency.
- Without quorum protection, if both sides accept `100` writes/minute for a `10`-minute partition, each side accumulates `100 x 10 = 1,000` writes the other has never seen — 2,000 divergent writes to reconcile.

## Code Sketch

```csharp
public static class Quorum
{
    // Majority quorum: floor(n / 2) + 1
    public static int Required(int clusterSize) => clusterSize / 2 + 1;

    public static bool CanAcceptWrites(int reachableNodes, int clusterSize) =>
        reachableNodes >= Required(clusterSize);
}

// 5-node cluster split 3 / 2:
Console.WriteLine(Quorum.Required(5));              // 3
Console.WriteLine(Quorum.CanAcceptWrites(3, 5));    // True  (majority side)
Console.WriteLine(Quorum.CanAcceptWrites(2, 5));    // False (minority side)
Console.WriteLine(Quorum.CanAcceptWrites(2, 3));    // True  (3-node cluster)
Console.WriteLine(Quorum.CanAcceptWrites(4, 7));    // True  (7-node cluster)
```

- Quorum protects consistency by sacrificing availability on the minority side; that trade-off must be a deliberate choice.
- Even-sized clusters waste a node: 4 nodes need a quorum of 3 and tolerate only 1 failure, the same as 3 nodes — prefer odd sizes.
- Heartbeat timeouts that are too aggressive cause false partitions, where a slow node is declared dead and a second primary is promoted while the first still writes.

## Key Takeaways

- Split brain is two partitions both acting as primary and diverging.
- Majority quorum ensures at most one side can accept writes.
- Fencing plus odd-sized clusters and careful timeouts complete the defence.
