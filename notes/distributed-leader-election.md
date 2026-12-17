# Leader Election in Distributed Systems

Many distributed systems let exactly one node make decisions — accepting writes, assigning work, or holding a lock — while the rest follow. Leader election is the protocol that picks that node and replaces it when it fails, without ever having two leaders acting at the same time.

## Why a Single Leader Helps

With one leader, ordering becomes easy: the leader serializes writes into a log and followers replay it. The hard part is agreeing on who the leader is when nodes crash or the network splits. Electing two leaders in different partitions (split-brain) can corrupt data, so election must be tied to a quorum: a candidate needs votes from a majority of nodes.

With 5 nodes, a majority is 3. Two different candidates cannot both collect 3 votes from the same 5 nodes in the same term, because that would require 6 votes. That simple arithmetic is the safety core of Raft and Paxos.

## Terms and Heartbeats (Raft Style)

Raft divides time into terms. Each term has at most one leader:

1. A follower that hears no heartbeat within a randomized timeout (say 150–300 ms) becomes a candidate, increments the term, and votes for itself.
2. It requests votes; a node grants at most one vote per term, and only to a candidate whose log is at least as up to date as its own.
3. On winning a majority, the candidate becomes leader and sends heartbeats (empty AppendEntries) to suppress new elections.

```csharp
public enum NodeRole { Follower, Candidate, Leader }

public sealed class ElectionState
{
    public int CurrentTerm { get; private set; }
    public int? VotedFor { get; private set; }
    public NodeRole Role { get; private set; } = NodeRole.Follower;

    public bool TryGrantVote(int candidateId, int candidateTerm)
    {
        if (candidateTerm < CurrentTerm) return false; // stale candidate
        if (candidateTerm > CurrentTerm)
        {
            CurrentTerm = candidateTerm;
            VotedFor = null;
            Role = NodeRole.Follower;
        }
        if (VotedFor is null || VotedFor == candidateId)
        {
            VotedFor = candidateId;
            return true;
        }
        return false; // already voted for someone else this term
    }
}
```

Randomized timeouts matter: if all followers timed out together, they would split the vote repeatedly and nobody would win.

## Worked Example

Five nodes, leader N1 crashes at t=0. Heartbeat interval is 50 ms, election timeouts are randomized between 150 and 300 ms.

- t=180 ms: N3 times out first, starts term 7, votes for itself (1 vote).
- N2, N4, N5 grant votes (they have not voted in term 7): N3 now has 4 votes, which is >= the majority of 3.
- N3 becomes leader and heartbeats every 50 ms; the others reset their timers.

Total unavailability is roughly one election timeout plus a round trip — a few hundred milliseconds in this setup. If N3 and N4 had timed out together and split votes 2–3, the 3-vote side still wins; a 2–2 split with one node down means waiting for the next randomized timeout.

## Leases and Fencing Tokens

Election alone is not enough: an old leader that was paused (GC stop, VM freeze) may wake up believing it still leads. Two defenses:

- **Leases:** the leader's authority expires after a fixed time unless renewed by a majority.
- **Fencing tokens:** every leadership change issues a monotonically increasing token; storage rejects writes carrying an older token than the highest it has seen.

## Key Takeaways

- A leader simplifies ordering, but election must guarantee at most one leader per term.
- Majority quorums make two simultaneous leaders arithmetically impossible (3 of 5 cannot overlap twice).
- Randomized election timeouts prevent repeated split votes.
- Pair election with leases or fencing tokens so a paused ex-leader cannot write.
