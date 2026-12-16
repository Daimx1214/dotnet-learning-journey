# Rendezvous Hashing (Highest Random Weight)

Rendezvous hashing assigns each key to a node by scoring every node for that key
and picking the highest score. The score is a hash of the key together with the
node's identifier, so all clients that know the same node list independently
agree on the assignment with no coordination. It is also called highest random
weight (HRW) hashing.

## The Basic Algorithm

For a key and a list of nodes, compute `score = Hash(key, nodeId)` for each node
and return the node with the maximum score. Because the hash looks random, each
node wins about 1/n of keys, giving balanced load. The cost is O(n) hash
computations per lookup, fine for tens or hundreds of nodes.

```csharp
string PickNode(string key, IReadOnlyList<string> nodes)
{
    string best = nodes[0];
    ulong bestScore = Hash(key, nodes[0]);
    for (int i = 1; i < nodes.Count; i++)
    {
        ulong score = Hash(key, nodes[i]);
        if (score > bestScore) { bestScore = score; best = nodes[i]; }
    }
    return best;
}
```

Use a stable hash (for example FNV-1a or xxHash over `key + nodeId`), never
`string.GetHashCode()`, which is randomized per process in .NET and would make
clients disagree.

## Why Movement Is Minimal

When a node is removed, only keys that were assigned to that node change: for
every other key, the winning node still has the highest score among the
survivors, because removing a loser does not change the maximum. Symmetrically,
when a node is added, a key moves only if the new node outscores its current
winner, which happens for about 1/(n+1) of keys. Unlike jump consistent hash,
any node can be added or removed, not just the last one, and node names can be
arbitrary strings.

## Worked Example

Suppose hashing the key `"user:42"` against three nodes gives these scores
(scaled to 0-1 for readability):

| Node | Score for "user:42" |
|------|---------------------|
| node-a | 0.31 |
| node-b | 0.87 |
| node-c | 0.54 |

The highest score is node-b at 0.87, so the key lives on node-b. If node-b is
removed, the key falls to node-c (0.54 beats node-a's 0.31), and every key not
on node-b keeps its node. If a node-d is added with score 0.92 for this key,
the key moves to node-d; if node-d scored 0.40, the key would stay on node-b.

## Weighted Rendezvous Hashing

To give bigger nodes more keys, transform each score with the node's weight.
One standard method converts the uniform score `u` in (0, 1] to
`-ln(u) / weight` and picks the smallest value; a node with twice the weight
then wins about twice as often. Another form uses `u^(1/weight)` and picks the
largest. Either way, weights let a node with double the capacity take roughly
double the share, for example weights 2, 1, 1 give expected shares of 50%, 25%,
and 25% of keys.

```csharp
double WeightedScore(double u, double weight) => -Math.Log(u) / weight;
// Pick the node with the smallest WeightedScore; u must be in (0, 1].
```

Guard against `u = 0`, since `Math.Log(0)` is negative infinity; derive `u`
from the hash as `(hash + 1) / 2^64` style scaling so it is never exactly zero.

## Common Pitfalls

- Using a per-process randomized hash, so different clients route the same key
  to different nodes.
- Hashing only the key or only the node instead of the pair; every key must get
  an independent ranking of nodes.
- Expecting O(1) lookup with thousands of nodes; scoring is linear, so very
  large fleets may prefer a ring or jump hash.
- Changing node identifiers casually: renaming a node changes all its scores
  and remaps its keys, exactly like removing and re-adding it.

## Key Takeaways

- Score every node with Hash(key, nodeId) and pick the highest score.
- Load is balanced at about 1/n of keys per node with no coordination needed.
- Removing a node only moves its own keys; adding one moves about 1/(n+1).
- Weighted variants use -ln(u)/weight so share is proportional to weight.
- The hash must be stable across processes and machines.
