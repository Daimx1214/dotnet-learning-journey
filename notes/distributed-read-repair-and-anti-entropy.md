# Read Repair and Anti-Entropy

Leaderless replicated stores (Dynamo-style systems such as Cassandra
and Riak) accept writes on any replica, so replicas inevitably drift
apart: a node is down during a write, a network partition splits the
cluster, or a write only reaches part of its quorum. Read repair and
anti-entropy are the two mechanisms that pull replicas back together
without a leader forcing agreement.

## Quorums First

Each key is stored on `N` replicas. A write waits for `W`
acknowledgements and a read asks `R` replicas. When `R + W > N`,
the read set and write set always overlap, so a read sees at least
one copy of the latest acknowledged write. Values carry versions
(timestamps or vector clocks) so the reader can tell which copy is
newest.

## Read Repair

During a quorum read, the coordinator compares the versions it got
back. If some replicas returned an older version (or nothing), the
coordinator writes the newest value back to those stale replicas in
the background. The read itself returns as soon as the quorum is
satisfied; the repair is asynchronous housekeeping.

```text
N = 3, W = 2, R = 2. Key "cart:42" updated to v5.

Replica A: v5   Replica B: v5   Replica C: v4 (was down for write)

Read contacts B and C -> sees v5 and v4 -> returns v5,
then read-repairs C by writing v5 to it in the background.
```

Read repair only fixes keys that are actually read. A key written
once and never read again can stay divergent on one replica
indefinitely, which is why a second mechanism exists.

## Anti-Entropy with Merkle Trees

Anti-entropy is a background sync process that compares replicas
whether or not anyone is reading. Comparing every key would be far
too expensive, so replicas build a Merkle tree: hash each key's
value, hash pairs of hashes together, up to a single root hash.

To sync, two replicas compare root hashes. If they match, the
replicas agree and nothing moves. If they differ, they walk down
the tree comparing child hashes, following only the branches that
differ, until they reach the exact key ranges that disagree. Only
those keys are transferred. Cassandra's `nodetool repair` works
this way, which is why it can validate terabytes while streaming
only the differences.

## Hinted Handoff and Sloppy Quorums

Two related tricks keep writes available during failures:

- **Hinted handoff** — if a replica that should store a key is down,
  another node temporarily stores the write along with a "hint"
  naming the intended owner. When the owner returns, the hint holder
  forwards the write and deletes its copy.
- **Sloppy quorum** — instead of insisting on `W` of the key's own
  `N` replicas, the write is accepted by any `W` reachable nodes
  (the extras hold hints). This favours availability during a
  partition, but weakens the `R + W > N` guarantee until handoff
  completes, because the newest copy may sit on a node outside the
  normal replica set that a read never contacts.

## Putting It Together

| Mechanism | Trigger | Fixes |
| --- | --- | --- |
| Read repair | A quorum read sees stale copies | Hot keys, quickly |
| Anti-entropy | Background schedule / manual repair | All keys, eventually |
| Hinted handoff | Replica returns after downtime | Writes it missed |
| Sloppy quorum | Partition or node failure | Write availability |

## Key Takeaways

- Leaderless stores converge through repair mechanisms, not a
  leader; versions let any node tell which copy is newest.
- Read repair fixes stale replicas noticed during quorum reads, but
  only for keys that get read.
- Merkle-tree anti-entropy compares replicas cheaply by hash and
  transfers only the differing key ranges.
- Hinted handoff and sloppy quorums keep writes flowing during
  failures, at the cost of weaker read guarantees until replicas
  converge again.
