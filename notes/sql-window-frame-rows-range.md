# SQL Window Frames: ROWS vs RANGE

Window functions with `ORDER BY` operate over a *frame*: the subset of
the partition considered for each row. The frame clause decides whether
that subset is counted in physical rows (`ROWS`) or in logical peer
groups (`RANGE`), and confusing the two is a classic source of wrong
running totals.

## Frame syntax

```sql
SUM(Amount) OVER (
    PARTITION BY CustomerId
    ORDER BY OrderDate
    ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
)
```

Frame boundaries include `UNBOUNDED PRECEDING`, `n PRECEDING`,
`CURRENT ROW`, `n FOLLOWING`, and `UNBOUNDED FOLLOWING`. With `ROWS`,
`n PRECEDING` means n physical rows back. With `RANGE`, offsets are
value-based (in SQL Server, `RANGE` supports only `UNBOUNDED` and
`CURRENT ROW` boundaries), and `CURRENT ROW` means *all peers*: every
row whose `ORDER BY` value equals the current row's.

## The default frame trap

If you write `OVER (ORDER BY OrderDate)` with no frame clause, SQL
Server (and standard SQL) defaults to:

```sql
RANGE BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
```

Because of peer semantics, duplicate `OrderDate` values all receive the
same running total, one that already includes every duplicate. Developers
expecting a row-by-row running total get totals that jump ahead, and the
bug only appears when duplicates exist, so tests with unique dates pass.

## Worked example: duplicate dates

Four orders, two sharing a date:

| OrderDate  | Amount |
|------------|--------|
| 2026-01-01 | 10     |
| 2026-01-02 | 20     |
| 2026-01-02 | 30     |
| 2026-01-03 | 40     |

```sql
SELECT
    OrderDate,
    Amount,
    SUM(Amount) OVER (ORDER BY OrderDate
        ROWS  BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) AS RowsTotal,
    SUM(Amount) OVER (ORDER BY OrderDate
        RANGE BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) AS RangeTotal
FROM Orders;
```

Verified results:

| OrderDate  | Amount | RowsTotal | RangeTotal |
|------------|--------|-----------|------------|
| 2026-01-01 | 10     | 10        | 10         |
| 2026-01-02 | 20     | 30        | 60         |
| 2026-01-02 | 30     | 60        | 60         |
| 2026-01-03 | 40     | 100       | 100        |

`ROWS` accumulates one row at a time: 10, 10+20=30, 30+30=60, 60+40=100.
`RANGE` treats both 2026-01-02 rows as peers, so each shows the total
including both: 10+20+30=60. Neither is wrong; they answer different
questions. For a per-row running total, `ROWS` is almost always intended.

## Sliding windows with ROWS

`ROWS BETWEEN n PRECEDING AND CURRENT ROW` gives a moving aggregate over
the last n+1 rows:

```sql
SUM(Amount) OVER (ORDER BY OrderDate
    ROWS BETWEEN 2 PRECEDING AND CURRENT ROW) AS Last3Sum
```

On the amounts 10, 20, 30, 40 this yields 10, 30, 60, 90: the last value
is 20+30+40=90, dropping the first row once the window is full. The same
pattern with `AVG` gives a moving average. Note the window counts rows,
not calendar days; for "last 7 days" with gaps in dates, a self-join or
`RANGE` with value offsets (supported in some engines) is needed.

## Pitfalls

- **Non-deterministic order**: with `ROWS` and duplicate `ORDER BY`
  values, which peer comes first is undefined, so intermediate totals can
  vary between runs. Add a unique tiebreaker, e.g.
  `ORDER BY OrderDate, OrderId`.
- **Forgetting the frame entirely** and silently getting `RANGE`
  peer behavior, as shown above.
- **`RANGE` with offsets** is not supported in SQL Server; engines differ,
  so check before porting.

## Key Takeaways

- The default frame with `ORDER BY` is `RANGE ... CURRENT ROW`, which
  groups peers and surprises with duplicate sort keys.
- Use explicit `ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW` for
  row-by-row running totals, plus a unique tiebreaker in `ORDER BY`.
- `ROWS BETWEEN n PRECEDING AND CURRENT ROW` is the moving-window idiom.
