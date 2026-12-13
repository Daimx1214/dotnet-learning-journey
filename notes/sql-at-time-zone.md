# SQL Server AT TIME ZONE

`AT TIME ZONE` (SQL Server 2016+) converts between time zones using the operating system's zone rules, including daylight saving time. It works with `datetimeoffset` values and named zones such as `'Pakistan Standard Time'` or `'UTC'`, which makes it far safer than hand-adding fixed hour offsets.

## The Two Directions

The operator behaves differently depending on the input type:

- `datetimeoffset AT TIME ZONE 'zone'` — keeps the same instant, re-expresses it in the target zone with the correct offset for that date.
- `datetime2 AT TIME ZONE 'zone'` — treats the naive value as wall-clock time in that zone and attaches the offset that was in effect then, producing a `datetimeoffset`.

```sql
-- Instant conversion: same moment, new zone
SELECT SYSDATETIMEOFFSET() AT TIME ZONE 'Pakistan Standard Time';

-- Wall-clock interpretation: "9am in Karachi" as an instant
SELECT CAST('2026-12-13T09:00:00' AS datetime2)
       AT TIME ZONE 'Pakistan Standard Time';
-- Result: 2026-12-13 09:00:00.0000000 +05:00
```

Pakistan does not observe DST, so Karachi is +05:00 all year.

## Chaining Conversions

To convert a stored UTC instant to a user's local wall-clock time, chain the operator: first attach UTC, then convert.

```sql
DECLARE @utc datetime2 = '2026-12-13T04:00:00'; -- stored UTC

SELECT @utc AT TIME ZONE 'UTC'
            AT TIME ZONE 'Pakistan Standard Time';
-- Result: 2026-12-13 09:00:00.0000000 +05:00
```

The first `AT TIME ZONE 'UTC'` turns the naive value into an instant; the second re-expresses that instant in Karachi time. Skipping the first step would wrongly treat 04:00 as already being Karachi wall-clock time.

## Discovering Zone Names

Zone names are Windows time zone IDs, listed by a system view:

```sql
SELECT name, current_utc_offset, is_currently_dst
FROM sys.time_zone_info
WHERE name LIKE '%Pakistan%' OR name LIKE '%Eastern%';
```

Note these are Windows names (`'Eastern Standard Time'`), not IANA names (`'America/New_York'`), although newer Azure SQL offerings also accept IANA names. Check `sys.time_zone_info` on your server instead of guessing.

## DST Worked Example

New York observes DST: EST is UTC-05:00 in winter, EDT is UTC-04:00 in summer. The same UTC instant therefore lands at different local times by season:

```sql
-- Winter: 2026-01-15 17:00 UTC -> 12:00 EST (-05:00)
SELECT CAST('2026-01-15T17:00:00' AS datetime2)
       AT TIME ZONE 'UTC' AT TIME ZONE 'Eastern Standard Time';
-- Result: 2026-01-15 12:00:00.0000000 -05:00

-- Summer: 2026-07-15 17:00 UTC -> 13:00 EDT (-04:00)
SELECT CAST('2026-07-15T17:00:00' AS datetime2)
       AT TIME ZONE 'UTC' AT TIME ZONE 'Eastern Standard Time';
-- Result: 2026-07-15 13:00:00.0000000 -04:00
```

A fixed `DATEADD(hour, -5, ...)` would be wrong for the summer row; that is the whole point of `AT TIME ZONE`. The reverse direction also handles the offset correctly: `2026-07-15 13:00` New York wall-clock converts back to 17:00 UTC because July is EDT (-04:00).

## Storing UTC

The reliable pattern is: store instants in UTC (`datetime2` holding UTC, or `datetimeoffset` normalised to +00:00), convert to the viewer's zone only for display, and convert user-entered local times to UTC on the way in. Never store naive local times from multiple zones in one column — the original zone is unrecoverable.

## Pitfalls

- Ambiguous wall-clock times during the autumn DST fall-back (the repeated hour) resolve using the offset from before the clock change (the DST offset); SQL Server does not warn you.
- Nonexistent times in the spring-forward gap are converted with the offset after the DST change, effectively shifting them forward.
- `AT TIME ZONE` on a `datetime` (not `datetime2`) still works but keeps the lower precision; prefer `datetime2`.
- Zone rules come from the server OS and its updates — an unpatched server can apply outdated DST rules for countries that changed them.

## Key Takeaways

- `datetimeoffset AT TIME ZONE` converts an instant; `datetime2 AT TIME ZONE` attaches an offset to wall-clock time.
- Chain `'UTC'` first when converting stored UTC to a local zone.
- Zone names are Windows IDs; discover them via `sys.time_zone_info`.
- DST is handled per-date: New York is -05:00 in January, -04:00 in July.
- Store UTC, convert only at the edges.
