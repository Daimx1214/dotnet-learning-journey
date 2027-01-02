# Maglev Consistent Hashing

Maglev is a consistent-hashing load-balancing scheme from Google that fills a large lookup table with backend names so that a flow hashes to one table slot and always reaches the same backend while the backend set is unchanged. It aims for even spread plus minimal disruption when a backend joins or leaves.

## How It Works

- Choose a table size `M` that is prime (Google's paper uses 65537 as an example) so the fill pattern cycles well.
- Each backend generates a pseudo-random permutation of table positions from its name using two hash values: a starting offset and a skip.
- Backends take turns claiming their next unclaimed permutation position until every slot is filled.
- A request or flow is hashed, reduced modulo `M`, and routed to the backend stored in that slot.
- When the backend set changes, the table is rebuilt; because permutations are stable, most slots keep the same backend.

## Worked Example

- Table size `M = 65537` slots with `5` healthy backends.
- Ideal share per backend: `65537 / 5 = 13107.4` slots, so in a perfectly even fill two backends would hold 13108 slots and three would hold 13107.
- Each backend therefore receives about `1 / 5 = 20%` of hashed flows.
- If one backend is removed, only roughly its ~20% of slots must move to the remaining backends; the other ~80% of flows keep their existing backend, preserving connection and cache locality.

## Code Sketch

```csharp
public sealed class MaglevTable
{
    private readonly string[] _table;

    public MaglevTable(IReadOnlyList<string> backends, int tableSize = 65537)
    {
        _table = new string[tableSize];
        var next = new int[backends.Count];
        var offsets = backends.Select(b => (int)(Hash(b, 1) % (uint)tableSize)).ToArray();
        var skips = backends.Select(b => (int)(Hash(b, 2) % (uint)(tableSize - 1)) + 1).ToArray();

        int filled = 0;
        while (filled < tableSize)
        {
            for (int i = 0; i < backends.Count && filled < tableSize; i++)
            {
                int pos = (offsets[i] + next[i] * skips[i]) % tableSize;
                while (_table[pos] is not null)
                {
                    next[i]++;
                    pos = (offsets[i] + next[i] * skips[i]) % tableSize;
                }
                _table[pos] = backends[i];
                next[i]++;
                filled++;
            }
        }
    }

    public string Pick(string flowKey) =>
        _table[(int)(Hash(flowKey, 0) % (uint)_table.Length)];

    private static uint Hash(string s, int seed) =>
        (uint)System.IO.Hashing.XxHash32.HashToUInt32(
            System.Text.Encoding.UTF8.GetBytes(s), seed);
}
```

- The sketch omits weighted backends; real deployments may give larger backends more turns during the fill.
- All load balancers must build the identical table (same backend names, same hash, same size) or flows will land inconsistently.
- Maglev balances hashed flows, not bytes or CPU cost, so a few heavy flows can still overload one backend.

## Key Takeaways

- A prime-sized, permutation-filled table gives near-even spread with O(1) lookup per flow.
- Backend changes remap roughly only the changed backend's share of flows.
- Consistency of the table across balancers is as important as the algorithm itself.
