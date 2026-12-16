# SQL Server datetime2 vs datetimeoffset

Both types store a date and time with up to 100-nanosecond precision, but only
`datetimeoffset` also stores the UTC offset the value was recorded with. Choosing
between them is really choosing whether the offset is part of the data or whether
every value is understood to be in one agreed zone, usually UTC.

## Precision and Range

`datetime2(n)` and `datetimeoffset(n)` accept fractional-second precision `n`
from 0 to 7; the default is 7, meaning 100-nanosecond ticks. Both cover
0001-01-01 through 9999-12-31, far wider than the legacy `datetime` type, which
starts in 1753 and rounds to increments of about 3.33 milliseconds. In .NET,
`datetime2` maps to `DateTime` and `datetimeoffset` maps to `DateTimeOffset`.

```sql
DECLARE @a datetime2(3)      = '2026-12-16 19:47:13.123';
DECLARE @b datetimeoffset(3) = '2026-12-16 19:47:13.123 +05:00';
SELECT @a AS Plain, @b AS WithOffset;
```

## Storage Sizes

Storage depends on the precision band, and the offset costs 2 extra bytes:

| Precision | datetime2 | datetimeoffset |
|-----------|-----------|----------------|
| 0 to 2    | 6 bytes   | 8 bytes        |
| 3 to 4    | 7 bytes   | 9 bytes        |
| 5 to 7    | 8 bytes   | 10 bytes       |

So `datetime2(0)` (whole seconds) takes 6 bytes, while the bare `datetime2`
default of precision 7 takes 8. For 10 million rows, `datetime2(0)` uses about
60 MB of value storage and `datetimeoffset(7)` about 100 MB, a 40 MB difference
before indexes. Always write the precision you actually need.

## Timezone Behaviour

A `datetime2` value has no zone at all: `'2026-12-16 19:47'` in Multan and the
same text in London compare as equal, which is only correct if the application
agrees every value is UTC. A `datetimeoffset` keeps its offset, and SQL Server
compares, sorts, and indexes values by their UTC instant, so
`'2026-12-16 19:47 +05:00'` equals `'2026-12-16 14:47 +00:00'` (19:47 minus
5 hours is 14:47 UTC) and sorts identically, while still displaying the original
offset when read back.

```sql
SELECT CASE
    WHEN CAST('2026-12-16 19:47 +05:00' AS datetimeoffset)
       = CAST('2026-12-16 14:47 +00:00' AS datetimeoffset)
    THEN 'same instant' ELSE 'different' END AS Result;
-- Result: same instant
```

The offset is a fixed number of hours and minutes, not a named time zone: it
does not know about daylight saving rules. `AT TIME ZONE` converts between UTC
and a named zone using the operating system's rules when you need that.

## Worked Example: Choosing for an Orders Table

An `Orders.CreatedAt` audit column only needs ordering and display in the
viewer's zone, so store UTC in `datetime2(3)` (millisecond precision, 7 bytes)
and convert at display time. A `Flights.DepartsAt` column is different: the
local wall-clock time at the departure airport is itself meaningful, so
`datetimeoffset(0)` (8 bytes) preserves "18:45 at -07:00" while still comparing
correctly against other instants. Using `datetime2` there would silently drop
which local time was meant.

## Common Pitfalls

- Storing local times in `datetime2` and later assuming they are UTC corrupts
  every comparison; pick one convention and name columns accordingly, such as
  `CreatedAtUtc`.
- `GETDATE()` returns server-local `datetime`; prefer `SYSUTCDATETIME()` for
  `datetime2` UTC columns and `SYSDATETIMEOFFSET()` for offset columns.
- Casting `datetimeoffset` to `datetime2` drops the offset without converting,
  so `'19:47 +05:00'` becomes `19:47`, not `14:47`. Convert first if you want UTC.
- Leaving precision at the default 7 wastes bytes and can cause rounding
  surprises when values round-trip through types with less precision.

## Key Takeaways

- `datetime2` stores a zone-less date-time; `datetimeoffset` also stores the UTC offset.
- Precision 0-2, 3-4, and 5-7 cost 6/7/8 bytes for `datetime2`, plus 2 for the offset.
- `datetimeoffset` compares and sorts by UTC instant but displays its original offset.
- Store UTC in `datetime2` for audit data; use `datetimeoffset` when local time matters.
- An offset is not a time zone; use `AT TIME ZONE` for daylight-saving-aware conversion.
