# The CAP Theorem

A distributed system cannot provide all three of these
guarantees at once, when a network partition occurs:

- **Consistency (C):** every read returns the most recent write,
  or an error. All nodes agree on the current value.
- **Availability (A):** every request receives a non-error
  response, even if it is not the most recent value.
- **Partition tolerance (P):** the system keeps operating when
  messages between nodes are lost or delayed.

A partition is not a rare disaster. In a real network, packets
are dropped, switches fail, and datacenters are cut off. Because
partitions do happen, partition tolerance is not optional — the
real choice is between consistency and availability **during a
partition**. When there is no partition, a system can provide
both.

## CP vs AP

A **CP system** chooses consistency during a partition: the side
of the partition that cannot reach a quorum refuses writes (and
sometimes reads) rather than risk divergence. The system is
unavailable to part of its users, but it never returns stale
data.

A **AP system** chooses availability during a partition: every
node keeps serving reads and writes with whatever data it has.
The system stays up everywhere, but different nodes can return
different values until the partition heals and the replicas
reconcile.

## Real Examples

- **etcd (CP).** etcd is the key-value store behind Kubernetes.
  It uses the Raft consensus protocol: a write succeeds only
  when a majority of nodes agree, so a minority partition
  cannot accept writes. Kubernetes control-plane data must never
  diverge, so etcd trades availability for consistency.
- **Apache Cassandra (AP).** Cassandra lets any node accept a
  write during a partition and reconciles later with anti-entropy
  repair and hinted handoff. A write can be lost if its node dies
  before replicating, but the cluster never stops serving.
  Its tunable consistency lets a single deployment slide between
  CP-like and AP-like behaviour per query.
- **Amazon DynamoDB (AP).** DynamoDB is the system from the
  original Dynamo paper: always writable, with eventual
  consistency and vector clocks to detect conflicting versions.
  A shopping cart that is briefly stale is acceptable; a cart
  that refuses writes during a network blip is not.
- **ZooKeeper (CP).** Like etcd, ZooKeeper requires a quorum
  and refuses writes from a minority partition. It is used for
  coordination — leader election, locks, configuration — where a
  wrong answer is worse than no answer.

## PACELC

CAP only describes behaviour **during a partition**. PACELC adds
the other half: **else**, when the system is running normally,
there is a trade-off between **latency** and **consistency**.
A system can answer from the nearest replica quickly (low
latency, eventual consistency) or wait to replicate to a quorum
first (higher latency, strong consistency). DynamoDB answers
fast and reconciles later (PA/EL); etcd waits for a quorum even
without a partition (PC/EC). CAP tells you what breaks in a
failure; PACELC tells you what you pay for every day.

## Common Misconceptions

- "Pick two of the three" is a simplification. You cannot pick
  C and A and drop P in a real distributed system, because
  partitions are a fact of networks, not a design choice.
- CAP says nothing about latency. A strongly consistent system
  can still be slow, and an available system can still be
  fast — that is PACELC territory.
- Consistency in CAP means **linearizability** — the strongest
  form, where every operation appears to happen at a single
  instant. Weaker models (causal, eventual) are separate choices
  a system makes after picking its CAP side.

## Key Takeaways

- CAP says a distributed system cannot guarantee consistency,
  availability, and partition tolerance all at once during a
  network partition.
- Because partitions are unavoidable, the real choice is CP
  (refuse writes, stay correct) versus AP (keep serving,
  reconcile later).
- etcd and ZooKeeper are CP: they need a quorum and refuse
  minority-partition writes. Cassandra and DynamoDB are AP:
  they keep serving and reconcile with anti-entropy repair.
- PACELC extends CAP to normal operation: when there is no
  partition, the trade-off is latency versus consistency.
- Consistency in CAP means linearizability, the strongest form;
  eventual consistency is a different, weaker guarantee.
