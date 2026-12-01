# Consistent Hashing

**Consistent hashing** solves a problem with naive sharding: if you assign keys with `hash(key) % N`, adding or removing one server reshuffles nearly every key. Consistent hashing places both servers and keys on the same ring, so adding or removing a node moves only about `1 / N` of the keys — the ones that belonged to that node.

## The Ring

Imagine the hash space as a circle (here, 0 to 359). Each node is placed on the ring at its hash position. Each key is placed at its hash position, and it belongs to the **first node clockwise** from it. If a key hashes past the last node, it wraps around to the first node on the ring.

```text
        0
       / \
  50 A     \
   |        360/0
  150 B
   |
  280 C
   |
  (wrap)
```

Nodes: A at 50, B at 150, C at 280. A key at position 200 belongs to C (next clockwise is 280). A key at 300 wraps around past 360 to A at 50.

## Virtual Nodes

Real nodes rarely spread evenly by chance — one node can end up owning half the ring. The fix is **virtual nodes**: each physical node is placed on the ring many times (e.g. 100–200 replicas, `A#0`, `A#1`, ...). A key maps to a virtual node, which maps back to its physical node. More replicas means a more even split, and removing a node still only moves its own share.

## Worked Example: Deterministic Hash

Hash function: sum of the character codes, mod 360. Nodes: A = 50, B = 150, C = 280.

Character codes: `u`=117, `s`=115, `e`=101, `r`=114, `:`=58, `o`=111, `d`=100, digits `1`=49, `2`=50, `9`=57.

**Key "user:1"**: 117 + 115 + 101 + 114 + 58 + 49 = **554**. 554 mod 360 = **194**. Next node clockwise from 194 is C at 280. So "user:1" -> **C**.

**Key "user:2"**: 117 + 115 + 101 + 114 + 58 + 50 = **555**. 555 mod 360 = **195**. Next clockwise from 195 is C at 280. So "user:2" -> **C**.

**Key "order:9"**: 111 + 114 + 100 + 101 + 114 + 58 + 57 = **655**. 655 mod 360 = **295**. Next clockwise from 295 is... there is no node past 295, so it wraps around the ring to A at 50. So "order:9" -> **A**.

Now add a node D at 200: only keys in (150, 200] move — "user:1" (194) and "user:2" (195) move from C to D, and nothing else changes. With naive `hash % N`, adding a fourth node would have moved roughly 3 out of every 4 keys.

## C# Sketch: Ring Lookup with SortedDictionary

```csharp
public sealed class ConsistentHashRing
{
    // SortedDictionary keeps node positions ordered, so "next clockwise"
    // is the first key greater than the hashed position.
    private readonly SortedDictionary<int, string> _ring = new();
    private const int RingSize = 360;

    public void AddNode(string node, int position) => _ring[position] = node;

    public void RemoveNode(int position) => _ring.Remove(position);

    public string GetNode(string key)
    {
        if (_ring.Count == 0)
            throw new InvalidOperationException("Ring is empty.");

        int hash = Hash(key);
        // First node at or after the hash; wrap to the first node if none.
        foreach (var kvp in _ring)
        {
            if (kvp.Key >= hash)
                return kvp.Value;
        }
        return _ring.First().Value;
    }

    // Simple deterministic hash: sum of char codes, mod the ring size.
    private static int Hash(string key)
    {
        int sum = 0;
        foreach (char c in key) sum += c;
        return sum % RingSize;
    }
}

// Usage:
var ring = new ConsistentHashRing();
ring.AddNode("A", 50);
ring.AddNode("B", 150);
ring.AddNode("C", 280);

Console.WriteLine(ring.GetNode("user:1"));   // C  (hash 194 -> next clockwise 280)
Console.WriteLine(ring.GetNode("user:2"));   // C  (hash 195 -> next clockwise 280)
Console.WriteLine(ring.GetNode("order:9"));  // A  (hash 295 -> wraps to 50)
```

For production use, replace the toy hash with a real one (MD5/SHA-1 of the key, or xxHash), use a ring of size 2^32, and add 100+ virtual nodes per physical node. The lookup above is O(N) in the number of ring entries; a binary search over a sorted array makes it O(log N).

## Where It Is Used

- **Distributed caches** (Memcached, DynamoDB): keys stay put when a cache node is added or removed.
- **Load balancers**: session affinity without a central lookup table.
- **Distributed databases** (Cassandra, Dynamo): partition ownership on the ring.
- **CDNs and object storage**: mapping objects to edge servers.

## Adding and Removing Nodes

The whole point of the ring is what happens when the topology changes. Removing a node moves only its own keys to their next clockwise neighbour; every other key stays exactly where it is.

```csharp
// Remove node B (150) from the ring A=50, B=150, C=280.
// Keys in (50, 150] belonged to B; they now belong to C (next clockwise, 280).
// Keys owned by A and C are untouched.
ring.RemoveNode(150);

// Add node D at 200: only keys in (150, 200] move (from C to D).
// "user:1" (194) and "user:2" (195) move to D; "order:9" (295) stays on A.
ring.AddNode("D", 200);
```

Contrast with naive sharding: `hash(key) % N` with N = 3 changing to N = 4 rehashes every key against a new modulus, so roughly 3 in 4 keys move to a different node — a full cache flush in practice. With consistent hashing, a node joining or leaving is a small, local event.

## Choosing a Hash Function

The toy hash in this note (sum of char codes mod 360) is for hand calculation only — it clusters badly on real keys, since similar strings produce similar sums. Production rings use a cryptographic or high-quality non-cryptographic hash (MD5, SHA-1, xxHash, MurmurHash) over the full 32-bit space, take the first 4 bytes as the position, and add 100–200 virtual nodes per physical node. The hash must be **deterministic** across processes and restarts: if two machines compute different positions for the same node, the ring disagrees and keys are lost.

## Key Takeaways

- Consistent hashing puts nodes and keys on the same ring; a key belongs to the first node clockwise from its hash.
- Adding or removing a node moves only about 1 / N of the keys, versus nearly all of them with `hash % N`.
- Virtual nodes (many ring positions per physical node) fix uneven load from random placement.
- With nodes A=50, B=150, C=280: "user:1" hashes to 194 -> C, "user:2" to 195 -> C, "order:9" to 295 -> wraps to A.
- A `SortedDictionary` of ring positions gives the "next clockwise" lookup directly, with wrap-around to the first entry.
- Production rings use a strong hash, a large ring (2^32), and hundreds of virtual nodes per physical node.
