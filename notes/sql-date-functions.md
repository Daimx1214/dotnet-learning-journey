# SQL Server Date Functions

Dates look simple until they are not: months have different lengths,
`DATEDIFF` counts boundaries instead of elapsed time, and a `datetime`
stored without a timezone means something different in Karachi than in
London. SQL Server's date functions are precise once you know exactly
what each one counts.

## DATEADD and DATEDIFF: Arithmetic and Difference

`DATEADD` shifts a date by a number of units; `DATEDIFF` counts how many
unit boundaries fall between two dates. That last phrase matters: it
counts boundaries, not full units.

```sql
SELECT DATEADD(day, 30, '2026-12-05');        -- 2027-01-04
SELECT DATEADD(month, 1, '2026-01-31');       -- 2026-02-28 (clamped)
SELECT DATEADD(year, -1, '2026-12-05');       -- 2025-12-05

SELECT DATEDIFF(day, '2026-12-05', '2026-12-06');   -- 1
SELECT DATEDIFF(month, '2026-01-31', '2026-02-01'); -- 1 (!)
SELECT DATEDIFF(year, '2026-12-31', '2027-01-01');  -- 1 (!)
```

`DATEDIFF(month, '2026-01-31', '2026-02-01')` returns 1 even though only
one day passed — the month boundary was crossed. Likewise a New Year's
Eve to New Year's Day gap is "1 year". Never use `DATEDIFF(year, ...)`
for a person's age; compute it properly:

```sql
-- Correct age in full years (birthdate 2006-03-10, today 2026-12-05)
DECLARE @dob date = '2006-03-10';
SELECT DATEDIFF(year, @dob, '2026-12-05')
     - CASE WHEN DATEADD(year, DATEDIFF(year, @dob, '2026-12-05'), @dob)
                 > '2026-12-05' THEN 1 ELSE 0 END;
-- 20 (birthday 2026-03-10 already passed; DATEDIFF alone would also say 20 here)
```

The `CASE` subtracts 1 when this year's birthday has not happened yet.
For a birthdate of `2006-12-10` against `2026-12-05` the same expression
gives 19, while plain `DATEDIFF(year, ...)` wrongly gives 20.

## DATEPART, DATENAME and DATETRUNC

`DATEPART` returns a number for one part of a date; `DATENAME` returns
the name; `DATETRUNC` (SQL Server 2022+) rounds a date down to a unit.

```sql
SELECT DATEPART(year, '2026-12-05');    -- 2026
SELECT DATEPART(weekday, '2026-12-05'); -- 7 (Saturday; depends on DATEFIRST)
SELECT DATENAME(weekday, '2026-12-05'); -- 'Saturday'
SELECT DATENAME(month, '2026-12-05');   -- 'December'
SELECT DATETRUNC(month, '2026-12-05 14:30:00'); -- 2026-12-01 00:00:00
SELECT DATETRUNC(day, '2026-12-05 14:30:00');   -- 2026-12-05 00:00:00
```

`DATEPART(weekday, ...)` depends on `SET DATEFIRST` (which day the week
starts on), so it is fragile across sessions — `DATENAME(weekday, ...)`
and an explicit `DATEPART(dw)` with a known `DATEFIRST` are safer. On
older servers without `DATETRUNC`, the equivalent of truncating to a
month is `DATEFROMPARTS(YEAR(d), MONTH(d), 1)`.

## EOMONTH: End of Month

`EOMONTH` returns the last day of the month containing a date, optionally
shifted by a number of months. It removes all the manual "last day"
arithmetic.

```sql
SELECT EOMONTH('2026-02-10');        -- 2026-02-28
SELECT EOMONTH('2024-02-10');        -- 2024-02-29 (leap year)
SELECT EOMONTH('2026-12-05', 1);     -- 2027-01-31
SELECT EOMONTH('2026-12-05', -1);    -- 2026-11-30

-- All orders placed in the current month
SELECT * FROM Orders
WHERE OrderDate >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
  AND OrderDate <= EOMONTH(GETDATE());
```

Note that `EOMONTH('2024-02-10')` is `2024-02-29`: leap years are handled
automatically, which is exactly the case hand-rolled arithmetic gets wrong.

## SYSDATETIME and Friends: What "Now" Means

| Function | Returns | Precision |
|---|---|---|
| `GETDATE()` | Local server time, `datetime` | ~3.33 ms |
| `SYSDATETIME()` | Local server time, `datetime2` | 100 ns |
| `SYSUTCDATETIME()` | UTC time, `datetime2` | 100 ns |
| `SYSDATETIMEOFFSET()` | Local time + offset, `datetimeoffset` | 100 ns |
| `GETUTCDATE()` | UTC time, `datetime` | ~3.33 ms |

Prefer `SYSUTCDATETIME()` for stored timestamps: UTC never has daylight
saving jumps, and you convert to a local zone only when displaying.
`SYSDATETIME()` is the modern replacement for `GETDATE()` — same value,
better precision, no legacy rounding.

## AT TIME ZONE: Converting Between Zones

`AT TIME ZONE` converts a timezone-less `datetime`/`datetime2` into a
`datetimeoffset`, or converts a `datetimeoffset` into another zone,
applying the correct daylight saving rules for the date.

```sql
-- A 10:00 meeting time in Karachi, stored as plain datetime
DECLARE @meeting datetime2 = '2026-12-05 10:00:00';
SELECT @meeting AT TIME ZONE 'Pakistan Standard Time';
-- 2026-12-05 10:00:00 +05:00

-- The same instant in London
SELECT (@meeting AT TIME ZONE 'Pakistan Standard Time')
        AT TIME ZONE 'GMT Standard Time';
-- 2026-12-05 05:00:00 +00:00 (December: London is on GMT, not BST)
```

The zone name is a Windows timezone name (`'Pakistan Standard Time'`,
`'GMT Standard Time'`, `'UTC'`), not an IANA name — `'Asia/Karachi'`
does not work. The conversion is date-aware: the same query in July
would give London as `+01:00` (BST) because daylight saving applies.

## Date Math Pitfalls

- **`DATEDIFF` counts boundaries**, not elapsed units — a 1-day gap can
  be "1 month" or "1 year". Use it for differences only when boundary
  counting is what you want.
- **Comparing a `datetime` column to a `date` is safe, but `CAST(col AS
  date) = '2026-12-05'` kills index seeks** on the column. Prefer a
  range: `col >= '2026-12-05' AND col < '2026-12-06'`.
- **`DATEADD(month, 1, '2026-01-31')` clamps to `2026-02-28`** — adding
  a month is not reversible across month ends.
- **Never store local times for events that cross zones.** Store UTC
  (`SYSUTCDATETIME()`) and convert with `AT TIME ZONE` on display.
- **`datetime` rounds to 1/300 s**; `datetime2` is exact. New columns
  should be `datetime2`.

## Worked Example: A Trial That Ends Exactly 14 Days Later

A trial starts `2026-12-05 14:30:00`. When does it end, and is a login
at `2026-12-19 14:29:59` still inside the trial?

```sql
DECLARE @start datetime2 = '2026-12-05 14:30:00';
SELECT DATEADD(day, 14, @start) AS TrialEnds;
-- 2026-12-19 14:30:00

SELECT CASE WHEN '2026-12-19 14:29:59' < DATEADD(day, 14, @start)
            THEN 'inside trial' ELSE 'expired' END;
-- 'inside trial' (one second before the deadline)

SELECT DATEDIFF(day, @start, '2026-12-19 14:29:59');
-- 14 (boundary count: Dec 5 -> Dec 19 crosses 14 midnights)
```

`DATEDIFF(day, ...)` says 14 even though only 13 days 23:59:59 have
elapsed — another boundary-counting surprise. Compare datetimes
directly (`login < DATEADD(...)`) instead of trusting the day count.

## Key Takeaways

- `DATEADD` shifts a date; `DATEDIFF` counts unit boundaries crossed,
  not full units elapsed — a 1-day gap can read as 1 month or 1 year.
- Compute age with `DATEDIFF(year, ...)` minus 1 when this year's
  birthday has not happened yet.
- `EOMONTH` gives the last day of a month and handles leap years
  automatically; `DATETRUNC` (2022+) rounds a datetime down to a unit.
- Store timestamps in UTC with `SYSUTCDATETIME()`; convert for display
  with `AT TIME ZONE`, using Windows zone names such as
  `'Pakistan Standard Time'`.
- Filter a whole day with a half-open range
  (`col >= '2026-12-05' AND col < '2026-12-06'`), never with
  `CAST(col AS date) = ...`, so the index still seeks.
- `DATEADD(month, 1, '2026-01-31')` clamps to `2026-02-28`: month
  arithmetic is not reversible across month ends.
