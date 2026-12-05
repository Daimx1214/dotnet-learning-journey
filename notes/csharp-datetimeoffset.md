# DateTimeOffset vs DateTime

`DateTime` and `DateTimeOffset` both represent a point in time, but they
answer different questions. `DateTime` stores a date and a clock time plus a
`Kind` flag (Unspecified, Local, or Utc) that says what the numbers *mean*.
`DateTimeOffset` stores the same clock time **plus the UTC offset that was in
effect**, so the instant it refers to is unambiguous: `UtcDateTime` is always
recoverable from it.

## What Each Type Actually Stores

```csharp
var dt  = new DateTime(2026, 12, 5, 19, 47, 0);                    // Kind: Unspecified
var dto = new DateTimeOffset(2026, 12, 5, 19, 47, 0, TimeSpan.FromHours(5));

Console.WriteLine(dt.Kind);          // Unspecified
Console.WriteLine(dto.Offset);       // 05:00:00
Console.WriteLine(dto.UtcDateTime);  // 2026-12-05 14:47:00Z
```

`dt` says "19:47" and nothing else — 19:47 where? `dto` says "19:47 at
UTC+05:00", which is exactly one instant: 14:47 UTC. Two `DateTimeOffset`
values with different offsets can represent the *same* instant, and `==`
compares instants, not wall-clock readings:

```csharp
var a = new DateTimeOffset(2026, 12, 5, 19, 47, 0, TimeSpan.FromHours(5));  // PKT
var b = new DateTimeOffset(2026, 12, 5, 14, 47, 0, TimeSpan.Zero);          // UTC
Console.WriteLine(a == b);          // True — same instant
Console.WriteLine(a.DateTime);      // 2026-12-05 19:47:00 (local part of a)
Console.WriteLine(b.DateTime);      // 2026-12-05 14:47:00 (local part of b)
```

## When to Use Each

**Use `DateTimeOffset`** for anything that is a real moment in the world:
timestamps, created/updated audit columns, scheduled events, log entries,
expiry times. It survives being passed between servers in different time
zones without silently changing meaning.

**Use `DateTime`** (with `Kind = Utc`) for pure UTC bookkeeping when no local
context is ever needed, and for calendar concepts that are not instants at
all: a date of birth, a daily alarm time ("08:00 every day"), a recurring
meeting rule. A birthday is not "born at 03:00 UTC", it is a date.

**Never use `DateTime` with `Kind = Local`** for stored data. Local depends
on the machine's time zone, so the same value means different instants on
different servers, and it breaks across daylight-saving transitions.

## Converting Between Them

```csharp
DateTime utc = new DateTime(2026, 12, 5, 14, 47, 0, DateTimeKind.Utc);

// DateTime -> DateTimeOffset (offset is taken from the Kind)
DateTimeOffset fromUtc   = new DateTimeOffset(utc);            // offset +00:00
DateTimeOffset fromLocal = new DateTimeOffset(DateTime.Now);   // machine's offset

// DateTimeOffset -> DateTime (loses the offset — pick deliberately)
DateTime asUtc   = dto.UtcDateTime;    // 14:47, Kind Utc
DateTime asLocal = dto.LocalDateTime;  // converted to the machine's zone

// Shift the same instant into another zone's wall-clock reading
DateTimeOffset inDubai = dto.ToOffset(TimeSpan.FromHours(4));
// 2026-12-05 18:47:00 +04:00 — same instant, Dubai wall clock
```

`ToOffset` never changes the instant, only the presentation. That is the
operation you want when displaying a stored timestamp to a user in their own
time zone.

## The DST Trap DateTimeOffset Does Not Solve

`DateTimeOffset` records the offset, but it cannot fix ambiguous or invalid
wall-clock times by itself. In US Eastern time, DST ends on 1 November 2026:
clocks go back from 02:00 to 01:00, so **01:30 happens twice** — once at
UTC-04:00 (EDT) and once at UTC-05:00 (EST).

```csharp
var first  = new DateTimeOffset(2026, 11, 1, 1, 30, 0, TimeSpan.FromHours(-4));
var second = new DateTimeOffset(2026, 11, 1, 1, 30, 0, TimeSpan.FromHours(-5));
Console.WriteLine(first  == second); // False — one hour apart
Console.WriteLine(first.UtcDateTime); // 2026-11-01 05:30:00Z
Console.WriteLine(second.UtcDateTime);// 2026-11-01 06:30:00Z
```

Same wall clock, different instants. If users schedule things by wall-clock
time in a DST-observing zone, store the `TimeZoneInfo` id alongside the
`DateTimeOffset` (or store UTC and re-derive the wall time on display), and
decide explicitly which occurrence an ambiguous time means.

## Storing in a Database

| Database column | Maps to | Notes |
|---|---|---|
| `datetimeoffset` (SQL Server) | `DateTimeOffset` | Keeps offset; comparisons use UTC instant |
| `timestamptz` (PostgreSQL) | `DateTimeOffset` | Stores UTC, renders in session zone |
| `datetime2` (SQL Server) | `DateTime` | No offset — only safe for pure UTC |
| `timestamp` (PostgreSQL) | `DateTime` | No zone — only safe for pure UTC |

EF Core maps `DateTimeOffset` to `datetimeoffset` / `timestamptz` by default.
For `timestamptz`, PostgreSQL normalizes to UTC on write, so the offset you
read back may differ from the one you wrote — the instant is identical.
If you need the original offset preserved, store it in a separate column.

```csharp
public class Order
{
    public int Id { get; set; }
    public DateTimeOffset PlacedAt { get; set; }   // datetimeoffset column
    public string PlacedAtZone { get; set; } = ""; // e.g. "Asia/Karachi"
}
```

A common mistake is storing `DateTime.Now` (Local) in a `datetime2` column
and later comparing it against `DateTime.UtcNow`. The comparison compiles
fine and is silently wrong by the machine's offset — five hours for a server
in Pakistan.

## Worked Example: Same Instant, Three Readings

Take one instant: 5 December 2026, 14:47 UTC.

| Representation | Value | Instant (UTC) |
|---|---|---|
| PKT wall clock | 19:47, offset +05:00 | 14:47 |
| Dubai wall clock | 18:47, offset +04:00 | 14:47 |
| UTC | 14:47, offset +00:00 | 14:47 |

Arithmetic checks out: 19:47 − 05:00 = 14:47, and 18:47 − 04:00 = 14:47.
All three `DateTimeOffset` values compare equal with `==`, while their
`.DateTime` parts (19:47, 18:47, 14:47) are all different. Adding a duration
also works on the instant: `dto.AddHours(2)` from 19:47 +05:00 gives
21:47 +05:00, i.e. 16:47 UTC — the offset is carried along unchanged.

## Key Takeaways

- `DateTimeOffset` pins a value to one instant via its UTC offset;
  `DateTime` alone is ambiguous unless its `Kind` is Utc.
- `==` on `DateTimeOffset` compares instants, so 19:47 +05:00 equals
  14:47 +00:00.
- Store real moments as `DateTimeOffset` (`datetimeoffset` /
  `timestamptz`); use plain `DateTime` only for calendar concepts like
  birthdays and recurring alarm times.
- `ToOffset` re-presents the same instant in another zone; it never moves
  the instant itself.
- DST makes some wall-clock times occur twice — store the time-zone id
  with the value when users schedule by wall clock.
- Never compare `DateTime.Now` against `DateTime.UtcNow`; the five-hour
  (or similar) gap is a silent, compiling bug.
