# LFU Cache Design

An LFU (Least Frequently Used) cache evicts the item used least often,
unlike LRU which evicts the item used least recently. A key accessed a
hundred times yesterday but not today survives in LFU, while LRU would
have thrown it away — that makes LFU a better fit for workloads with hot
keys that stay hot.

## O(1) design: two dictionaries and a minimum frequency

Three structures give O(1) `Get` and `Put`:

- `Dictionary<int, Node> keyToNode` — the key to its node (key, value,
  frequency).
- `Dictionary<int, LinkedList<Node>> freqToNodes` — one doubly linked
  list per frequency, ordered most-recently-used first within that
  frequency.
- `int minFreq` — the smallest frequency currently present, so eviction
  never has to scan for it.

On `Get(key)`: if the node exists, move it from the list for its old
frequency to the list for frequency + 1 (insert at the head, most
recent), and if the old list is now empty and it was the minimum
frequency, bump `minFreq` up by one.

On `Put(key, value)`: if the key exists, update its value and bump its
frequency like a `Get`. If it is new and the cache is full, evict the
tail (least recently used) node of the `minFreq` list, then insert the new
node at frequency 1 and set `minFreq = 1`.

## Implementation

```csharp
public sealed class LfuCache
{
    private sealed class Node(int key, int value)
    {
        public int Key { get; } = key;
        public int Value { get; set; } = value;
        public int Freq { get; set; } = 1;
    }

    private readonly int _capacity;
    private readonly Dictionary<int, LinkedListNode<Node>> _nodes = new();
    private readonly Dictionary<int, LinkedList<Node>> _freqLists = new();
    private int _minFreq;

    public LfuCache(int capacity) => _capacity = capacity;

    public int Get(int key)
    {
        if (!_nodes.TryGetValue(key, out var node)) return -1;
        Bump(node);
        return node.Value.Value;
    }

    public void Put(int key, int value)
    {
        if (_capacity == 0) return;

        if (_nodes.TryGetValue(key, out var existing))
        {
            existing.Value.Value = value;
            Bump(existing);
            return;
        }

        if (_nodes.Count == _capacity)
        {
            var victim = _freqLists[_minFreq].Last!;
            _freqLists[_minFreq].RemoveLast();
            _nodes.Remove(victim.Value.Key);
        }

        var node = new Node(key, value);
        _nodes[key] = GetList(1).AddFirst(node);
        _minFreq = 1;
    }

    private void Bump(LinkedListNode<Node> node)
    {
        int freq = node.Value.Freq;
        _freqLists[freq].Remove(node);
        if (_freqLists[freq].Count == 0 && freq == _minFreq)
            _minFreq++;
        node.Value.Freq++;
        GetList(node.Value.Freq).AddFirst(node);
    }

    private LinkedList<Node> GetList(int freq)
    {
        if (!_freqLists.TryGetValue(freq, out var list))
            _freqLists[freq] = list = new LinkedList<Node>();
        return list;
    }
}
```

Note the head/tail convention: `AddFirst` puts the most recently used
node of a frequency at the head, so the tail is always the least recently
used node of that frequency — the eviction victim.

## Worked example (capacity 2)

| Step | Operation | Cache state (key: freq) | Result |
|---|---|---|---|
| 1 | `Put(1, 1)` | 1:1 | — |
| 2 | `Put(2, 2)` | 1:1, 2:1 | — |
| 3 | `Get(1)` | 1:2, 2:1 | `1` |
| 4 | `Put(3, 3)` | cache full, minFreq = 1, evict LRU of freq 1 → key 2 | — |
| 5 | `Get(2)` | key 2 is gone | `-1` |
| 6 | `Get(3)` | 1:2, 3:2 | `3` |
| 7 | `Get(1)` | 1:3, 3:2 | `1` |

Step 4 is the heart of LFU: key 1 survives despite being older, because
it was used twice while key 2 was used once. After step 6 both keys sit
at frequency 2, so the next eviction would fall back to LRU within that
frequency — key 3 would go first, since key 1 was used most recently.

## Complexity

| Operation | Time | Space |
|---|---|---|
| `Get` | O(1) | O(capacity) total |
| `Put` (new key) | O(1) | O(capacity) total |
| `Put` (existing key) | O(1) | O(capacity) total |
| Eviction | O(1) — victim is the tail of the `minFreq` list | — |

Every operation is a constant number of dictionary lookups and linked
list splices; nothing ever scans the cache.

## Key Takeaways

- LFU evicts by use count, not recency, so long-term hot keys survive while one-hit wonders are evicted.
- O(1) needs a key-to-node dictionary, a frequency-to-linked-list dictionary, and a tracked `minFreq`.
- Ties inside one frequency break by LRU: evict the tail of that frequency's list.
- Bumping a frequency must also maintain `minFreq` when the old minimum-frequency list empties.
- New keys always enter at frequency 1, so a burst of fresh keys cannot evict a genuinely hot key.
