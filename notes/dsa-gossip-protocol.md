# The Gossip Protocol

Gossip (epidemic) protocols spread information through a cluster the way rumors spread through a crowd: each node periodically picks a few random peers and exchanges what it knows. No coordinator is needed, and the information reaches everyone surprisingly fast.

## How Gossip Spreads

In each round, every node selects `k` random peers (the fanout, often 2–3) and shares its state — membership lists, failure suspicions, or data digests. Peers merge what they receive. Because informed nodes keep spreading, growth is exponential at first, like an epidemic.

```csharp
public sealed class GossipNode
{
    private readonly Random _random = new();
    public HashSet<string> KnownFacts { get; } = new();

    // One gossip round: push our facts to k random peers
    public void GossipRound(IReadOnlyList<GossipNode> peers, int fanout)
    {
        foreach (var peer in peers.OrderBy(_ => _random.Next()).Take(fanout))
        {
            peer.KnownFacts.UnionWith(KnownFacts);
        }
    }
}
```

Merging must be safe to repeat: union of sets, max of versions, or last-writer-wins by timestamp all work because receiving the same fact twice changes nothing (idempotence).

## Worked Example: How Fast Is It?

Cluster of 1,000 nodes, fanout 2, one node starts with a new fact. In the ideal case the informed count roughly triples each round (each informed node can inform 2 new ones):

| Round | Informed (approx.) |
| --- | --- |
| 0 | 1 |
| 1 | 3 |
| 2 | 9 |
| 3 | 27 |
| 4 | 81 |
| 5 | 243 |
| 6 | 729 |
| 7 | ~1,000 (all) |

So about 7 rounds suffice in the ideal model; in practice random peer choices cause some overlap, and real systems budget roughly `log(N)` to a few times `log(N)` rounds — for 1,000 nodes, `log2(1000) ≈ 10`. At one round per second, the whole cluster converges in about 10 seconds, with each node sending only 2 messages per round.

## Failure Detection with Gossip (SWIM Style)

Gossip is also how systems like Cassandra and Consul (SWIM protocol) detect failures without a central monitor:

1. Each node probes one random peer per period with a ping.
2. No reply? It asks `k` other nodes to ping the suspect indirectly.
3. Still nothing: the node is marked suspected, and that suspicion is gossiped.
4. If the node is actually alive, it refutes the suspicion by gossiping a higher incarnation number.

This keeps detection load constant per node no matter how large the cluster grows — unlike all-to-all heartbeats, which cost O(N²) messages.

## Trade-Offs

- **Strengths:** no single point of failure, constant per-node load, tolerates packet loss and churn, scales to thousands of nodes.
- **Weaknesses:** only eventual consistency — for a few rounds, nodes disagree; bandwidth is spent re-sending known facts unless digests are exchanged first; convergence time is probabilistic, not guaranteed.

## Key Takeaways

- Each node shares state with a few random peers per round; merges must be idempotent.
- Spread is exponential: a fact reaches N nodes in about O(log N) rounds.
- Fanout 2–3 with one round per second converges a 1,000-node cluster in ~10 seconds.
- Gossip doubles as scalable failure detection, as in SWIM, Cassandra, and Consul.
