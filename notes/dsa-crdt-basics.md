# CRDTs: Conflict-Free Replicated Data Types

A CRDT is a data type designed so that replicas can be updated independently — even offline — and later merged with a guaranteed identical result, no coordination or conflict resolution code required. They power collaborative editors, shopping carts that sync across devices, and multi-region counters.

## The Merge Must Be a Join

State-based CRDTs (CvRDTs) work when the merge operation is:

- **Commutative:** merge(A, B) = merge(B, A)
- **Associative:** merge(merge(A, B), C) = merge(A, merge(B, C))
- **Idempotent:** merge(A, A) = A

If those hold, replicas converge to the same state no matter what order updates arrive in, and duplicates are harmless. The state effectively only moves "upward" in a partial order — it never needs to roll back.

## Example 1: G-Counter (Grow-Only Counter)

Each replica owns one slot and only increments its own slot. The value is the sum of slots; merging takes the per-slot maximum.

```csharp
public sealed class GCounter
{
    private readonly int[] _slots;
    private readonly int _replicaId;

    public GCounter(int replicaCount, int replicaId)
    {
        _slots = new int[replicaCount];
        _replicaId = replicaId;
    }

    public void Increment() => _slots[_replicaId]++;
    public int Value => _slots.Sum();

    public void Merge(GCounter other)
    {
        for (int i = 0; i < _slots.Length; i++)
            _slots[i] = Math.Max(_slots[i], other._slots[i]);
    }
}
```

Worked example: replicas A and B start at `[0,0]`. A increments 3 times → `[3,0]`, value 3. B increments 2 times → `[0,2]`, value 2. After merging both ways, both hold `[3,2]`, value 5. No increment is lost, even though neither replica saw the other's updates. A PN-Counter adds a second G-Counter for decrements and subtracts.

## Example 2: LWW Register and OR-Set

- **Last-Writer-Wins register:** store `(value, timestamp, replicaId)`; merge keeps the entry with the highest timestamp (replicaId breaks ties). Simple, but concurrent writes silently discard one value, and clock skew can pick the "wrong" winner.
- **OR-Set (Observed-Remove Set):** each addition gets a unique tag. Removing an element only removes the tags the remover had observed, so a concurrent re-add survives. This gives "add wins" semantics, which suits carts and collaborator lists.

```csharp
// OR-Set sketch: element -> set of unique add-tags
var adds = new Dictionary<string, HashSet<Guid>>();

void Add(string item) =>
    (adds.TryGetValue(item, out var tags) ? tags : adds[item] = new())
        .Add(Guid.NewGuid());

// Remove deletes only observed tags; a concurrent Add's tag remains,
// so the item stays present after merge.
void Remove(string item) => adds.Remove(item);

bool Contains(string item) =>
    adds.TryGetValue(item, out var tags) && tags.Count > 0;
```

## Costs and Limits

- Metadata grows: OR-Set tags and per-replica slots accumulate and need garbage collection once all replicas have seen them (causal stability).
- Not every type has a natural CRDT; some semantics (e.g. "balance never negative") cannot be enforced without coordination.
- Convergence is eventual: replicas may temporarily disagree, so the UI must tolerate it.

## Key Takeaways

- CRDT merges are commutative, associative, and idempotent, so replicas always converge.
- G-Counter: per-replica slots, merge by max, value is the sum — no lost increments.
- LWW registers are simple but drop concurrent writes; OR-Sets give add-wins semantics.
- The price is metadata growth and only eventual consistency.
