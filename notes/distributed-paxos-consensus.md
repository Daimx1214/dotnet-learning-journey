# Paxos Consensus

Paxos is the classic algorithm for getting a group of unreliable machines to agree on a single value — and, by running it repeatedly, on an ordered log of values. It tolerates crash failures as long as a majority of nodes are alive and can communicate. It is famously hard to understand from the original paper, but the core idea is small: agreement is reached by getting a majority to accept a proposal, in a way that any later majority must overlap the earlier one.

## Roles

Nodes can play several roles at once:

| Role | Job |
| --- | --- |
| Proposer | Suggests a value for agreement |
| Acceptor | Votes on proposals; the memory of the system |
| Learner | Finds out which value was chosen |

Acceptors are the critical group: a value is chosen when a majority of acceptors have accepted it. Because any two majorities overlap in at least one acceptor, a later proposer is guaranteed to hear from someone who knows about an earlier chosen value. That overlap is the whole safety argument.

## The Two Phases

Each proposal carries a unique, increasing proposal number (often a counter combined with the proposer's ID, so numbers from different proposers never collide).

**Phase 1 — Prepare / Promise.** The proposer sends `Prepare(n)` to a majority of acceptors. An acceptor that has not seen a higher number replies with a promise: "I will not accept any proposal numbered lower than n", plus the highest-numbered proposal it has already accepted, if any.

**Phase 2 — Accept / Accepted.** If a majority promised, the proposer sends `Accept(n, v)`. The value `v` is not freely chosen: if any acceptor reported a previously accepted value, the proposer must propose the one with the highest proposal number. Only if nobody had accepted anything may the proposer use its own value. Acceptors accept unless they have since promised a higher number. When a majority accepts, the value is chosen, and learners are informed.

```
Proposer                Acceptors (majority)
   │ ── Prepare(n) ───────► │
   │ ◄── Promise(n, prev) ─ │
   │ ── Accept(n, v) ─────► │
   │ ◄── Accepted(n) ────── │   v is now chosen
```

The rule forcing the proposer to adopt a previously accepted value is what guarantees safety: once a value might have been chosen, every later round is forced to re-propose it, so two different values can never both win.

## Safety vs Liveness

Paxos guarantees safety unconditionally: two different values are never chosen, even with message loss, delays, reordering, and nodes crashing and recovering (acceptors must persist their promises and accepted values to disk, or a restarted acceptor could break its promise). Liveness is weaker: progress requires a majority of acceptors reachable and, in practice, one proposer able to complete both phases without interference.

That interference is the dueling proposers problem: proposer A prepares with number 5, proposer B prepares with 6 (invalidating A's promises), A retries with 7, B with 8, and neither ever reaches phase 2. Safety holds throughout — nothing wrong is chosen — but nothing is chosen at all. Real systems solve this by electing a single leader to be the only proposer, which is the bridge to Multi-Paxos: elect a leader once, then run many agreement rounds (one per log entry) with phase 1 skipped while the leader remains stable.

## Paxos vs Raft

Raft was designed as a more understandable alternative and is what this repo's Raft note covers: a strong leader replicates log entries to followers, and leadership is maintained by heartbeats and elections with terms. The contrast:

| Aspect | Paxos | Raft |
| --- | --- | --- |
| Leadership | Optional; any node may propose | Central; one leader per term |
| Log structure | Each slot agreed independently; gaps possible | Leader forces its log onto followers; no gaps |
| Understandability | Notorious; many variants (Multi-Paxos, Fast Paxos) | Designed for clarity, one canonical algorithm |
| Failure behaviour | Safe always; progress needs a stable proposer | Safe always; progress needs a stable leader |

Both need a majority alive, both persist state before replying, and both are crash-fault tolerant only — neither handles Byzantine (maliciously lying) nodes.

## From One Value to a Log

Agreeing on a single value is rarely the real goal; systems want an ordered log of commands (a replicated state machine). Multi-Paxos runs one Paxos instance per log slot, with a stable leader skipping phase 1 for subsequent slots, so each new entry costs one round trip to a majority. This is the design inside systems such as Google's Chubby lock service and Spanner's replication layer. The details — leader leases, log compaction via snapshots, membership changes — are where implementations earn their complexity, and they are largely the same problems Raft addresses with its more prescriptive structure.

## Key Takeaways

- Paxos chooses a value when a majority of acceptors accept it; overlapping majorities make the choice safe.
- Prepare/Promise reserves a proposal number; Accept must adopt any previously accepted value, which is the core safety rule.
- Safety always holds; liveness can stall with dueling proposers, so real systems elect a single leader (Multi-Paxos).
- Raft trades Paxos's flexibility for a strong-leader design that is easier to implement correctly.
