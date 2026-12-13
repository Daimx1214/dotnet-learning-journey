# CollectionsMarshal: Zero-Copy Access to Collections

`System.Runtime.InteropServices.CollectionsMarshal` exposes the internal storage of `List<T>` and `Dictionary<TKey, TValue>` for high-performance code. It lets you get a `Span<T>` over a list's backing array and a `ref` directly into a dictionary entry, avoiding copies and double lookups. The trade-off is that you take responsibility for invariants the collection normally protects.

## AsSpan: A Span Over a List

```csharp
using System.Runtime.InteropServices;

var numbers = new List<int> { 5, 3, 8, 1 };
Span<int> span = CollectionsMarshal.AsSpan(numbers);

span.Sort();                 // sorts the list in place: 1, 3, 5, 8
span[0] = 42;                // writes through to the list
Console.WriteLine(numbers[0]); // 42
```

No array is copied; the span points at the list's internal buffer. This makes span-based APIs (sorting, searching, `BinarySearch`, hashing) usable on lists without `ToArray()`.

## GetValueRefOrAddDefault: One Lookup, Ref Access

The classic "increment a counter in a dictionary" does two hash lookups: `TryGetValue`, then the indexer setter. `GetValueRefOrAddDefault` does one and returns a `ref` to the stored value:

```csharp
var counts = new Dictionary<string, int>();

foreach (string word in words)
{
    ref int count = ref CollectionsMarshal
        .GetValueRefOrAddDefault(counts, word, out bool exists);
    count++; // mutates the entry in place
}
```

If the key is absent, a default value (`0` here) is inserted and `exists` is `false`. The same pattern works for accumulating into a struct value without copying it out and back.

## SetCount: Pre-Sizing a List for Filling

`SetCount` sets a list's `Count` directly, growing the backing array if needed. Combined with `AsSpan`, it lets you fill a list through a span, for example when a low-level API writes into a span you provide:

```csharp
var buffer = new List<byte>();
CollectionsMarshal.SetCount(buffer, 1024);

Span<byte> span = CollectionsMarshal.AsSpan(buffer);
int written = stream.Read(span);

CollectionsMarshal.SetCount(buffer, written); // trim to actual data
```

Elements beyond the old count are default-initialised (`0`/`null`), so the list is always in a valid state — but if `T` is a reference type, the new slots contain `null` until you fill them.

## Invalidation Pitfalls

This is where CollectionsMarshal bites. The span or ref points into internal storage; anything that reallocates that storage leaves you holding a pointer to a stale array:

- Adding to the list after `AsSpan` can resize the backing array; the old span now refers to an abandoned copy, and writes to it are silently lost (or worse, read stale data).
- Adding a key to the dictionary can resize its buckets, invalidating a `ref` obtained from `GetValueRefOrAddDefault`.
- Removing items shifts list elements, so indices in a held span change meaning.

Rule: obtain the span/ref, use it immediately, and do not mutate the collection's size while holding it. Never store a span or ref in a field.

## When to Use It

- Hot paths where profiling shows `ToArray()` copies or double dictionary lookups actually costing time.
- Interop with span-based APIs that need to read or fill your list's storage.
- Word-count / aggregation loops over large inputs.

For ordinary application code, `list.ToArray()`, `TryGetValue`, and `dictionary[key] = value` are clearer and safe. CollectionsMarshal is an optimisation tool, not a default.

## Key Takeaways

- `CollectionsMarshal.AsSpan(list)` gives a zero-copy span over the buffer.
- `GetValueRefOrAddDefault` does one lookup and returns a mutable `ref`.
- `SetCount` pre-sizes a list so you can fill it through its span.
- Resizing the collection invalidates held spans and refs — use immediately.
- Reach for it only where profiling justifies the risk.
