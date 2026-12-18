# Quorum Reads and Writes in Distributed Systems

In a replicated system, a quorum is the minimum number of replicas that must agree before an operation is considered successful. Quorums let a system stay available when some replicas are down, while still guaranteeing that reads see the latest completed write — if the numbers are chosen correctly.

## N, R, and W

Three numbers describe the setup:

- **N** — total number of replicas holding a copy of the data.
- **W** — how many replicas must acknowledge a write before it succeeds.
- **R** — how many replicas must respond to a read before it returns.

The key condition is **R + W > N**. When it holds, any read set and any write set overlap in at least one replica, so a read always contacts at least one replica that has the latest completed write. The reader picks the newest version among the responses (using version numbers or timestamps).

## Worked Example: N = 3, R = 2, W = 2

With three replicas (A, B, C), a write succeeds after 2 acknowledgements, and a read waits for 2 responses. Here R + W = 4 > 3, so the condition holds. Suppose a write lands on A and B while C is down. A later read contacts any two replicas: if it asks B and C, B has the new value and C has the old one, so the reader returns B's newer version. There is no pair the read could pick that misses the write entirely, because every pair shares at least one member with {A, B}.

The trade-offs are tunable. W = N makes writes slow and unavailable if any replica is down, but allows R = 1 fast reads. W = 1 makes writes fast but forces R = N for the overlap guarantee. R = W = 2 with N = 3 is the common balanced choice: the system tolerates one replica being down for both reads and writes.

## Sloppy Quorum and Hinted Handoff

Strict quorums require the specific replicas responsible for a key. A **sloppy quorum** relaxes this during failures: if a responsible replica is down, the write goes to some other healthy node instead, so availability stays high. That stand-in node stores a **hint** saying which replica the data really belongs to, and when the original replica recovers, the hinted handoff delivers the data to it. The cost is weaker guarantees during the failure window — a read may not see the write until handoff completes.

## Read Repair

When a quorum read finds replicas disagreeing, the coordinator can fix the stale ones in the background by writing the newest version back to them. This is **read repair**. It heals divergence lazily, driven by actual reads, and complements anti-entropy processes that compare replicas periodically. Frequently read data converges quickly; cold data may stay divergent longer.

## Quorum Is Not Consensus

A quorum gives overlap, not agreement on ordering. Two concurrent writes can both succeed on different replica sets, and the system then needs version vectors, last-write-wins, or application-level merging to reconcile them. Consensus protocols (Raft, Paxos) go further: they agree on a single ordered log of operations, giving linearizable behaviour at higher coordination cost. Quorum systems (Dynamo-style stores like Cassandra and DynamoDB) trade that strength for availability and low latency.

## A Numeric Availability Check

With N = 3, R = 2, W = 2, the system tolerates one replica failure for both reads and writes, because any two surviving replicas can form both quorums. If two replicas fail, neither reads nor writes can reach quorum, and the system must refuse operations (or degrade to sloppy quorum) rather than risk serving stale data silently.

Contrast that with N = 3, R = 1, W = 3: reads succeed with any single replica up, but one failure blocks all writes. And N = 3, R = 1, W = 1 gives R + W = 2, which is not greater than 3, so a read can easily miss the latest write — that configuration is eventually consistent with no read-your-writes guarantee.

Versioning matters as much as the arithmetic. Replicas need a way to decide which copy is newer: logical clocks, version vectors, or wall-clock timestamps with last-write-wins. Without trustworthy version comparison, an overlapping read still cannot tell which value to return.

## Choosing R and W in Practice

Start from the failure you must survive. To keep working with f replicas down out of N, you need R <= N - f and W <= N - f, while still keeping R + W > N. For N = 3 and f = 1, that forces R = W = 2 exactly. For N = 5 and f = 2, R = W = 3 works and gives stronger overlap. Larger quorums cost latency, because each operation waits for more replicas and the slowest responder sets the pace.

## Key Takeaways

- R + W > N guarantees every read overlaps the last completed write in at least one replica.
- N = 3, R = 2, W = 2 tolerates one replica down for both reads and writes.
- Sloppy quorum plus hinted handoff keeps writes available during failures, at the cost of weaker visibility until handoff.
- Read repair heals stale replicas during reads; quorum alone does not order concurrent writes like consensus does.
