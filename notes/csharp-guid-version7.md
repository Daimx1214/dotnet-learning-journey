# Time-Ordered GUIDs with Guid.CreateVersion7 (.NET 9)

Random GUIDs (version 4) are unique but hostile to database indexes: every
insert lands at a random position in a B-tree, causing page splits and poor
cache locality. UUID version 7 (RFC 9562) fixes this by putting a timestamp
in the most significant bits, so new values sort after older ones. .NET 9
added native support through `Guid.CreateVersion7()`.

## The UUIDv7 Layout

A version 7 UUID is 128 bits, laid out as:

| Field | Bits | Meaning |
|---|---|---|
| `unix_ts_ms` | 48 | Milliseconds since the Unix epoch |
| `ver` | 4 | Always `0111` (7) |
| `rand_a` | 12 | Random |
| `var` | 2 | Always `10` (RFC 9562 variant) |
| `rand_b` | 62 | Random |

That leaves 74 random bits, so collisions within the same millisecond are
still astronomically unlikely. In the familiar string form the timestamp
comes first, which is what makes lexicographic sorting match time order.

## Creating Them

```csharp
Guid id = Guid.CreateVersion7();
Console.WriteLine(id);          // e.g. 01941f29-7c00-7a3f-9b1c-...
Console.WriteLine(id.Version);  // 7

// Backfill / deterministic tests: supply the timestamp explicitly.
var when = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
Guid backfilled = Guid.CreateVersion7(when);
Console.WriteLine(backfilled);  // starts with 01941f29-7c00-7...
```

`Guid.Version` and `Guid.Variant` were also added in .NET 9, so you can
inspect which flavour of GUID you were handed.

## Worked Example: Reading the Timestamp Back

There is no public API to extract the timestamp, but the first 48 bits of
the string form are the Unix time in milliseconds. For
2025-01-01T00:00:00Z that is 1,735,689,600,000 ms, which is `0x01941F297C00`
in hex (verified). So every v7 GUID created in that exact millisecond starts
with `01941f29-7c00-7`, and one created a second later starts with a larger
prefix. Sorting the strings therefore sorts by creation time (to millisecond
resolution; ties fall back to the random bits).

```csharp
static DateTimeOffset ExtractTimestamp(Guid id)
{
    string hex = id.ToString("N");            // 32 hex digits, no dashes
    long ms = Convert.ToInt64(hex[..12], 16); // first 48 bits
    return DateTimeOffset.FromUnixTimeMilliseconds(ms);
}
```

## Why Databases Like Them

- Inserts append near the end of the primary-key B-tree instead of scattering,
  so pages fill sequentially and fewer page splits occur.
- Recently created rows cluster together, improving buffer-pool cache hits.
- You keep client-side ID generation (no round-trip, no central sequence).

One caveat: SQL Server's `uniqueidentifier` comparison order is not plain
byte order — it compares the last groups first — so the locality benefit
there is much smaller than in PostgreSQL (`uuid`) or when storing as
`binary(16)`/`char(36)` with a binary collation. Check your store before
assuming the win.

## Pitfalls

- **Not a secret.** The timestamp is public and the value is partly
  predictable. Never use v7 GUIDs as session tokens, password-reset tokens,
  or anything that must be unguessable; use `RandomNumberGenerator` there.
- **Leaks creation time.** Anyone seeing the ID learns when the row was made,
  to the millisecond. That is sometimes information you do not want to share.
- **Clock skew.** IDs from a machine with a fast clock sort ahead of IDs from
  a correct one. Ordering is approximate, not a global sequence.
- **.NET 9+ only.** On older targets you need a third-party UUIDv7 generator
  or your own implementation.

## Key Takeaways

- `Guid.CreateVersion7()` (.NET 9) embeds a 48-bit millisecond timestamp,
  making IDs roughly time-ordered while keeping 74 random bits.
- The win is index locality for primary keys, strongest where the database
  compares UUIDs in byte/string order.
- Time-ordered means predictable: fine for identifiers, wrong for secrets.
