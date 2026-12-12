# DATE_BUCKET in SQL Server 2022

`DATE_BUCKET` rounds a date or time down to the start of a fixed
interval — a month, a quarter, two weeks, six hours — so rows can be
grouped into buckets with a plain `GROUP BY`. It replaces the
hand-rolled `DATEDIFF` arithmetic that reporting queries used to
need, and it is available in SQL Server 2022 and Azure SQL.

## Syntax

```sql
DATE_BUCKET(datepart, number, date [, origin])
```

- `datepart` is the unit: `year`, `quarter`, `month`, `week`,
  `day`, `hour`, `minute`, `second`, or `millisecond`.
- `number` is the bucket width in that unit, so
  `DATE_BUCKET(WEEK, 2, ...)` makes two-week buckets.
- `date` is the value being bucketed.
- `origin` is the anchor the buckets are counted from. It defaults
  to `1900-01-01 00:00:00`, which was a Monday.

The result is the start of the bucket containing `date`; the bucket
runs from that value up to, but not including, the next bucket start.
The return type matches the type of the `date` argument.

## Worked Examples

```sql
DECLARE @d date = '2026-12-12';   -- a Saturday

SELECT DATE_BUCKET(MONTH, 1, @d);  -- 2026-12-01
SELECT DATE_BUCKET(MONTH, 3, @d);  -- 2026-10-01
SELECT DATE_BUCKET(WEEK, 1, @d);   -- 2026-12-07
```

The three-month buckets counted from January 1900 land on
January/April/July/October, so 12 December falls in the bucket that
starts 1 October — the calendar quarter. Weekly buckets start on
Mondays because the default origin, 1 January 1900, was a Monday;
Saturday 12 December 2026 belongs to the week starting Monday
7 December. Note that this ignores `@@DATEFIRST` entirely.

## Choosing an Origin

Pass an explicit origin when buckets must align to a business
calendar instead of 1900 — for example, two-week payroll periods
starting 1 December 2026:

```sql
DECLARE @origin date = '2026-12-01';

SELECT DATE_BUCKET(WEEK, 2, CAST('2026-12-12' AS date), @origin);
-- 2026-12-01  (11 days after the origin, still in bucket 1)

SELECT DATE_BUCKET(WEEK, 2, CAST('2026-12-20' AS date), @origin);
-- 2026-12-15  (19 days after the origin, bucket 2 starts day 14)
```

Grouping then becomes a one-liner:

```sql
SELECT DATE_BUCKET(MONTH, 1, OrderDate) AS BucketStart,
       COUNT(*) AS Orders,
       SUM(Total) AS Revenue
FROM dbo.Orders
GROUP BY DATE_BUCKET(MONTH, 1, OrderDate)
ORDER BY BucketStart;
```

## Pitfalls and When to Use

- A bare string literal is rejected for the `date` argument
  ("Argument data type varchar is invalid"); cast it or use a typed
  variable or column, as in the examples above.
- `origin` must have exactly the same data type as `date`; mixing
  `date` with `datetime2` raises an error.
- Bucket alignment is anchored to the origin, not to the data.
  `DATE_BUCKET(DAY, 7, ...)` with the default origin gives
  Monday-start weeks; a different start day needs a different origin.
- Empty buckets produce no rows. For a continuous time series, join
  against a generated list of bucket starts.
- Reach for it in reporting and time-series aggregation; for
  "start of month" alone, `DATE_BUCKET(MONTH, 1, d)` is clearer
  than the old `DATEADD`/`DATEDIFF` trick.

## Key Takeaways

- `DATE_BUCKET(datepart, number, date [, origin])` returns the
  start of the fixed interval containing `date`.
- The default origin is 1900-01-01, a Monday, so weekly buckets
  start on Mondays regardless of `@@DATEFIRST`.
- An explicit origin aligns buckets to a fiscal or payroll calendar.
- `origin` and `date` must share a data type, and string literals
  must be cast.
- It turns bucketed aggregation into a simple `GROUP BY`.
