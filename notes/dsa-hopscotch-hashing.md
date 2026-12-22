# Hopscotch Hashing: Every Key Stays Near Home

Hopscotch hashing is an open-addressing hash table scheme (Herlihy, Shavit, and Tzafrir, 2008)
built around one guarantee: every key lives within a small, fixed neighbourhood of its home
bucket. Lookups therefore only ever scan a few slots — and, crucially for concurrent tables, a
reader can check those slots without locking the whole table. The name comes from insertion, which
"hops" an empty slot backwards toward the new key's home by swapping it with keys that can afford
to move.

## Neighbourhoods and the hop bitmap

Fix a neighbourhood size H, commonly 32 or 64 so it fits in a machine word. A key with home bucket
`h` must be stored in one of the slots `h, h+1, ..., h+H-1` (wrapping around the table). Each
bucket also stores an H-bit bitmap: bit `i` of bucket `h`'s bitmap is set exactly when slot `h+i`
holds a key whose home is `h`. A lookup reads the bitmap, then checks only the flagged slots — at
most H of them, usually far fewer, and all within one or two cache lines.

Insertion is where the hopping happens:

1. Probe forward from the home bucket to find the first empty slot, however far.
2. If it is inside the neighbourhood, place the key there and set the bitmap bit.
3. If it is too far, look backwards from the empty slot for a key that can move into it while
   staying inside *its own* neighbourhood. Swap: that key moves forward, the empty slot moves
   backwards. Repeat until the empty slot is within reach of the new key's home.
4. If no key can move (the neighbourhood is genuinely saturated), grow the table and rehash.

## Worked example: one hop

Take a table of 16 slots with H = 4, and insert keys with these home buckets: `a`→5, `b`→5, `c`→6,
`d`→5, then `e`→5.

- `a` takes slot 5 (offset 0 from home).
- `b` finds 5 full, takes slot 6 (offset 1).
- `c` (home 6) finds 6 full, takes slot 7 (offset 1).
- `d` (home 5) probes past 5, 6, 7 and takes slot 8 — offset 3, still inside the neighbourhood 5–8.

Slots 5–8 now hold `a b c d`, and bucket 5's bitmap has bits 0, 1, 3 set (a, b, d live at offsets
0, 1, 3), while bucket 6's bitmap has bit 1 set (c at offset 1).

Now insert `e` (home 5). The first empty slot is 9, which is offset 4 — one step outside the
neighbourhood, so `e` cannot go there directly. Look backwards from slot 9: `d` at slot 8 has home
5, and moving it to 9 would put it at offset 4, outside its own neighbourhood — not allowed. Next,
`c` at slot 7 has home 6, and slot 9 is offset 3 from 6 — allowed. So `c` hops from 7 to 9 (bucket
6's bitmap changes from bit 1 to bit 3), the empty slot is now 7, and `e` takes it at offset 2.
Final layout of slots 5–9: `a b e d c`, with offsets from home of 0, 1, 2, 3, 3 — every key inside
its neighbourhood, and bucket 5's bitmap is now bits 0, 1, 2, 3 (`1111`): a lookup for any home-5
key scans exactly slots 5–8.

## A minimal C# sketch

```csharp
public sealed class HopscotchTable {
    private const int H = 32;                 // neighbourhood size
    private readonly int?[] _slots; private readonly uint[] _hopInfo; // keys, bitmaps
    public HopscotchTable(int capacity)
    { _slots = new int?[capacity]; _hopInfo = new uint[capacity]; }
    private int Home(int key) => (int)((uint)key.GetHashCode() % (uint)_slots.Length);
    public bool Contains(int key) {
        int home = Home(key);
        uint bits = _hopInfo[home];
        while (bits != 0) {
            int offset = BitOperations.TrailingZeroCount(bits);
            if (_slots[(home + offset) % _slots.Length] == key) return true;
            bits &= bits - 1; // clear lowest set bit
        }
        return false;
    }
    public bool TryInsert(int key) {
        int home = Home(key);
        int empty = home;
        while (_slots[empty] is not null) empty = (empty + 1) % _slots.Length;
        while (Distance(home, empty) >= H) {
            bool moved = false;
            for (int back = H - 1; back >= 1 && !moved; back--) {
                int from = Mod(empty - back);
                if (_slots[from] is int candidate && Distance(Home(candidate), empty) < H)
                { MoveKey(from, empty); empty = from; moved = true; } // fixes bitmaps
            }
            if (!moved) return false; // saturated: caller must resize
        }
        _slots[empty] = key;
        _hopInfo[home] |= 1u << Distance(home, empty);
        return true;
    }
    // Distance, Mod, MoveKey are small helpers (MoveKey fixes the bitmap bits).
}
```

## Complexity, use cases, and pitfalls

Lookup is bounded by H slot checks in the worst case and typically touches one cache line, which
makes hopscotch hashing fast in practice and friendly to lock-free readers: a concurrent
`Contains` needs no lock because keys never move far from home, and the bitmap tells it exactly
where to look. Insertion is amortised O(1) at moderate load factors, but the displacement search
makes it more expensive than plain linear probing, and it fails outright when a neighbourhood
saturates even if the table overall has room — the signal to resize.


- Deletion is easy (clear the slot and its bitmap bit), unlike linear probing where deletions break probe chains. No tombstones needed.
- Keep the load factor moderate (around 0.7–0.9). As the table fills, hops get longer and insertion failures more frequent.
- H = 32 with a 32-bit bitmap is the classic choice; larger H tolerates higher load but widens every lookup scan.
- Compared with cuckoo hashing, hopscotch never evicts a key far from home, which is exactly what makes concurrent lookups simple.

## Key Takeaways

- Every key is guaranteed to sit within H slots of its home bucket, and a per-bucket bitmap records exactly which of those slots hold keys for that bucket.
- Insertion finds an empty slot, then hops it backwards by swapping with keys that can move forward without leaving their own neighbourhoods.
- Lookups scan at most H slots in one or two cache lines and can run lock-free.
- Deletion needs no tombstones; saturation of a neighbourhood means resize.
