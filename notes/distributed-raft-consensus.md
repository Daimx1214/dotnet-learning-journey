# Raft Consensus

Raft is a consensus algorithm for keeping a replicated log consistent across a cluster of servers. It was designed to be understandable: it splits consensus into three sub-problems — leader election, log replication, and safety — and solves each one separately. etcd, Consul, and CockroachDB all use Raft (or a variant of it) to agree on shared state.

## Terms and Server States

Time in Raft is divided into **terms**, numbered sequentially starting at 1. Every server is always in one of three states:

- **Leader**: handles all client requests and replicates log entries to the other servers.
- **Follower**: passively receives entries from the leader and votes in elections.
- **Candidate**: a follower that has not heard from a leader and is trying to become one.

Each term has at most one leader. Terms act as a logical clock: if two servers disagree about who the leader is, the one with the higher term wins, and a server that sees a higher term immediately steps down to follower.

## Leader Election

If a follower receives no heartbeat from a leader within its **election timeout** (typically 150–300 ms, randomized per server), it becomes a candidate, increments its term, votes for itself, and sends `RequestVote` RPCs to the other servers.

```text
Follower (term 4, no heartbeat for 220 ms)
  -> Candidate (term 5), votes for self
  -> RequestVote(term 5) to all peers
  -> Receives votes from a majority
  -> Leader (term 5), starts sending heartbeats
```

The randomized timeout is the key detail: if two servers time out at once and split the vote, both time out again at different moments, so one of them wins the next round instead of the cluster deadlocking in repeated split votes. A candidate wins by collecting a **majority** of votes — in a 5-node cluster, 3 votes (itself plus 2 others). A server votes for at most one candidate per term, and only if the candidate's log is at least as up-to-date as its own.

## Log Replication

The leader maintains a log of entries; each entry has an index and the term in which it was created. Clients send commands only to the leader, which appends them to its log and replicates them to followers with `AppendEntries` RPCs (which double as heartbeats when there is nothing new).

```text
Leader log:   [1:t1] [2:t1] [3:t2] [4:t2]   <- new client command appended as [4:t2]
Follower A:   [1:t1] [2:t1] [3:t2] [4:t2]   <- replicated
Follower B:   [1:t1] [2:t1] [3:t2]          <- still catching up
```

An entry is **committed** once it is stored on a majority of servers. The leader tracks a `commitIndex` — the highest index known to be on a majority — and tells followers about it in the next heartbeat, at which point they apply the entry to their state machines. The **Leader Completeness** property guarantees that any entry committed in a term is present in the log of every future leader, because a candidate cannot win without a majority, and a majority always overlaps the majority that committed the entry.

If a follower's log conflicts with the leader's (it has entries from an old leader that were never committed), the leader forces it to overwrite them: `AppendEntries` includes the index and term of the entry before the new ones, and the follower rejects the RPC if that entry does not match, so the leader backs up one entry at a time until the logs agree.

## Quorum Math

Raft needs a majority (quorum) for both elections and commits, which is what lets it survive failures:

| Cluster size | Quorum (majority) | Failures tolerated |
| --- | --- | --- |
| 3 nodes | 2 | 1 |
| 5 nodes | 3 | 2 |
| 7 nodes | 4 | 3 |

The rule is `quorum = floor(n / 2) + 1`. A 3-node cluster survives 1 failure; a 5-node cluster survives 2. Even numbers add no fault tolerance — a 4-node cluster still tolerates only 1 failure (quorum 3) — so production clusters use odd sizes. Two majorities in the same cluster always overlap in at least one server, which is the property that prevents two different leaders from being elected in the same term and two different values from being committed at the same index.

## Leader Failure

When a leader crashes, followers stop receiving heartbeats, their election timeouts fire, and a new election begins. The new leader may have a log that is missing the old leader's last uncommitted entries — those entries are simply lost (they were never acknowledged to the client as committed) and the new leader overwrites them. Committed entries are never lost, by the Leader Completeness property above.

```csharp
// Simplified view of the election timeout loop on a follower.
while (running)
{
    bool heartbeatReceived = await WaitForHeartbeatAsync(electionTimeout);
    if (!heartbeatReceived)
    {
        await StartElectionAsync(); // Become candidate, request votes.
    }
}
```

In practice, failover takes roughly one election timeout plus the time to replicate the new leader's first entries — typically well under a second with the usual 150–300 ms timeouts. Clients that were talking to the dead leader retry, discover the new leader (usually via a redirect or a membership list), and resend unacknowledged commands.

## Raft vs Paxos

Raft and Paxos solve the same problem and offer the same guarantees, but Raft was designed for understandability: it separates election, replication, and safety into distinct mechanisms, while Paxos folds them into a single, harder-to-follow protocol. In one line: **Raft is Paxos reorganized so that a working engineer can hold the whole algorithm in their head.**

## Key Takeaways

- Raft splits consensus into leader election, log replication, and safety, with time divided into numbered terms.
- A server becomes a candidate after a randomized election timeout with no heartbeat, and wins by collecting a majority of votes.
- The leader replicates entries with `AppendEntries`; an entry is committed once a majority stores it, and the `commitIndex` marks what is safe to apply.
- Quorum is `floor(n / 2) + 1`: a 5-node cluster tolerates 2 failures, and even-sized clusters add no fault tolerance.
- Leader failure triggers a new election; uncommitted entries may be lost, but committed entries are guaranteed to survive in every future leader's log.
