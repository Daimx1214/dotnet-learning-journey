# Byzantine Fault Tolerance

Most consensus protocols assume nodes either work correctly or stop.
Byzantine fault tolerance (BFT) handles the harder case: a faulty node
can behave arbitrarily — lie, send different messages to different
peers, or collude with other faulty nodes. The name comes from the
Byzantine Generals Problem, where generals must agree on a plan even
though some of them are traitors sending conflicting orders.

## Crash Faults vs Byzantine Faults

| Fault type | Behaviour | Example protocols |
| --- | --- | --- |
| Crash fault | Node stops, or messages are lost/delayed | Raft, Paxos |
| Byzantine fault | Node sends wrong, conflicting, or malicious messages | PBFT, Tendermint/CometBFT |

Raft and Paxos are crash-fault tolerant: a node that is alive is
assumed to follow the protocol honestly. That assumption is fine
inside one company's datacenter, where all nodes run the same trusted
code. It breaks when nodes belong to mutually distrusting parties, or
when a compromised machine could actively corrupt the result.

## Why 3f + 1 Replicas

To tolerate `f` Byzantine nodes, a BFT system needs at least
`3f + 1` replicas, and decisions need a quorum of `2f + 1` agreeing
replicas. The reasoning is quorum intersection: any two quorums of
`2f + 1` out of `3f + 1` overlap in at least `f + 1` nodes, so at
least one node in the overlap is honest. That honest node prevents
two conflicting decisions from both collecting a quorum.

Contrast with crash-only systems: Raft tolerates `f` crashes with
`2f + 1` nodes and a majority quorum, because a crashed node cannot
vote for two different values. Byzantine nodes can, which is exactly
what the extra `f` replicas pay for.

```text
f = 1 Byzantine node  ->  4 replicas, quorum of 3
f = 2 Byzantine nodes ->  7 replicas, quorum of 5
f = 3 Byzantine nodes -> 10 replicas, quorum of 7
```

## PBFT in Three Phases

Practical Byzantine Fault Tolerance (PBFT, 1999) was the first BFT
protocol fast enough for real use. For each client request, with one
node acting as primary (leader) for the current view:

1. **Pre-prepare** — the primary assigns the request a sequence
   number and broadcasts it.
2. **Prepare** — replicas broadcast that they accept this sequence
   number for this request. Once a replica sees `2f + 1` matching
   prepares, the request is "prepared": no different request can be
   prepared at that sequence number.
3. **Commit** — replicas broadcast commit messages. With `2f + 1`
   commits, the request is committed and can be executed, and the
   result is final even if the primary was Byzantine.

If the primary misbehaves or stalls, replicas run a view change to
elect a new primary, carrying over anything that may have been
prepared. Messages are signed, so a Byzantine node cannot forge
another node's vote.

## Where BFT Is Used, and Its Cost

BFT fits permissioned systems where participants are known but not
fully trusted: consortium blockchains between banks or supply-chain
partners, and BFT state-machine replication such as CometBFT
(Tendermint), which requires more than two thirds of voting power to
agree on each block.

The cost is real. Classic PBFT sends O(n²) messages per request
because every replica talks to every other replica in the prepare
and commit phases, and it needs `3f + 1` machines instead of
`2f + 1`. That keeps practical BFT clusters small (tens of nodes,
not thousands). Inside a single trusted deployment, Raft or Paxos
gives the same safety against crashes with far less overhead — BFT
is only worth paying for when dishonest behaviour is a genuine
possibility, not just failure.

## Key Takeaways

- Crash faults mean nodes stop; Byzantine faults mean nodes can lie
  and equivocate, which Raft and Paxos do not defend against.
- Tolerating `f` Byzantine nodes needs `3f + 1` replicas and
  `2f + 1` quorums, so any two quorums overlap in an honest node.
- PBFT reaches agreement through pre-prepare, prepare, and commit
  phases, with view changes to replace a faulty primary.
- O(n²) messaging and extra replicas make BFT expensive; use it for
  mutually distrusting participants, not ordinary internal services.
