# Heartbeat Failure Detectors: Fixed Timeout vs Phi Accrual

In a distributed system you can never know for certain that another node has crashed —
a slow node and a dead node look identical from the outside. Failure detectors turn
that uncertainty into a decision: nodes exchange periodic heartbeats, and a detector
decides when the silence has lasted long enough to declare a peer dead and trigger
failover, rebalancing, or removal from a cluster.

## The fixed-timeout approach

The simplest detector: expect a heartbeat every `T` milliseconds; if none arrives for
`k × T`, mark the node down. It is easy to reason about and easy to tune badly:

- Timeout too short: a garbage-collection pause, a congested network, or a busy CPU
  delays heartbeats, and a healthy node is declared dead. The cluster then does
  expensive, pointless work — re-replicating data, electing new leaders — and may flap
  as the node rejoins.
- Timeout too long: real failures take ages to detect, and requests keep timing out
  against a corpse.

The core problem is that a single threshold cannot fit both a quiet LAN and a jittery
WAN, or even the same network at different times of day.

## Phi accrual: suspicion as a probability

The phi accrual failure detector (Hayashibara et al., used by Cassandra and Akka) keeps
a sliding window of recent heartbeat inter-arrival times and models them with a normal
distribution: mean `μ`, standard deviation `σ`. When the time since the last heartbeat
is `t`, it computes the probability that a heartbeat would arrive later than `t` by
chance, `P_later(t)`, and reports:

```text
phi = -log10(P_later(t))
```

Phi reads like a suspicion level in orders of magnitude: phi = 1 means "10% chance this
delay is normal", phi = 2 means 1%, phi = 8 means one in a hundred million. The
application picks a threshold (Cassandra defaults to 8) and treats anything above it as
dead. Because `μ` and `σ` adapt to observed behaviour, the same threshold works on a
fast network and a slow one — the detector learns what "late" means here.

## Worked numeric example

Suppose heartbeats arrive every 1,000 ms on average with `σ = 200` ms, and the last one
was `t` ms ago. Using the normal distribution's tail probabilities:

```text
t = 1400 ms   z = (1400-1000)/200 = 2   P_later ≈ 0.0228    phi = -log10(0.0228)   ≈ 1.64
t = 1600 ms   z = 3                     P_later ≈ 0.00135   phi = -log10(0.00135)  ≈ 2.87
t = 1800 ms   z = 4                     P_later ≈ 3.17e-5   phi = -log10(3.17e-5)  ≈ 4.50
```

So with a threshold of phi = 3, this node is declared dead after roughly 1,630 ms of
silence — but if the network gets jitterier and `σ` grows to 400 ms, the same threshold
automatically waits longer (z = 3 now means t = 2,200 ms), cutting false positives
without anyone retuning a timeout. Conversely, on a metronome-steady network with tiny
`σ`, detection becomes fast. A fixed timeout of, say, 3,000 ms would be slower than
necessary in the first case and no safer in the second.

Implementation details that matter:

- The window is bounded (Cassandra samples up to 1,000 intervals) so the model tracks
  current conditions, and a minimum standard deviation is enforced so a run of perfectly
  regular heartbeats does not make the detector hypersensitive.
- Phi is a continuous value, so different consumers can use different thresholds: a
  load balancer might stop sending traffic at phi = 3 while the membership layer waits
  for phi = 8 before removing the node.

## False positives are unavoidable

No detector can distinguish "crashed" from "partitioned" or "paused for 30 seconds by a
stop-the-world GC". Every design is a trade-off between detection speed (completeness)
and false alarms (accuracy). Systems therefore pair detection with safeguards: fencing
tokens so a wrongly-declared-dead node cannot keep writing, quorum requirements so a
minority partition cannot take over, and grace periods before destructive cleanup.

## SWIM and gossip-based detection

Heartbeating every node from every node costs O(n²) messages. SWIM (Scalable
Weakly-consistent Infection-style Membership), used by Consul/Serf and Cassandra's
gossip layer, fixes the scaling: each period, a node pings one random peer; if no ack
arrives, it asks a few other peers to ping the suspect indirectly (ruling out a broken
path between just those two), and only then marks it suspect and gossips that suspicion
around the cluster. Load per node stays constant regardless of cluster size, and
indirect probing sharply reduces false positives from local network glitches.

## Key Takeaways

- A failure detector guesses; crashed, slow, and partitioned nodes look the same.
- Fixed timeouts force one threshold onto networks whose behaviour changes over time.
- Phi accrual models heartbeat arrival times and reports suspicion as
  `-log10(P_later)`, adapting automatically to jitter.
- Pair any detector with fencing/quorums, because false positives will happen.
- SWIM-style gossip keeps detection load constant per node as the cluster grows.
