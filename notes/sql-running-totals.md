# Running Totals with Window Functions

A **running total** (cumulative sum) adds each row's value to
all the rows before it. It is the backbone of "sales so far
this month", "balance after each transaction", and "progress
toward a target" reports. The window-function form is one
expression — no self-join, no correlated subquery, and a single
scan.

## The Basic Form

```sql
CREATE TABLE DailySales (SaleDate date PRIMARY KEY, Amount int);

INSERT INTO DailySales VALUES
    ('2026-12-01', 100),
    ('2026-12-02', 150),
    ('2026-12-03',  50),
    ('2026-12-04', 200);

SELECT
    SaleDate,
    Amount,
    SUM(Amount) OVER (
        ORDER BY SaleDate
        ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
    ) AS RunningTotal
FROM DailySales
ORDER BY SaleDate;
```

| SaleDate   | Amount | RunningTotal |
|------------|--------|--------------|
| 2026-12-01 | 100    | 100          |
| 2026-12-02 | 150    | 250          |
| 2026-12-03 | 50     | 300          |
| 2026-12-04 | 200    | 500          |

Check: `100`, `100 + 150 = 250`, `250 + 50 = 300`,
`300 + 200 = 500`. A running total can also restart per group
with `PARTITION BY`, e.g. `SUM(Amount) OVER (PARTITION BY
Region ORDER BY SaleDate ...)` gives a separate cumulative sum
for each region.

## ROWS vs RANGE: The Frame Matters

The **frame** is the set of rows the window function sees. Two
frame units exist:

- `ROWS` — counts physical rows: "the rows from the start up
  to this row".
- `RANGE` — counts peers by value: "all rows whose `ORDER BY`
  value is in range", so rows tied on the ordering key share
  one frame.

The difference only shows when the ordering key has duplicate
values. Add a second sale on Dec 2:

```sql
INSERT INTO DailySales VALUES ('2026-12-02', 70);
```

Now the rows are Dec 1: 100, Dec 2: 150, Dec 2: 70, Dec 3: 50.

```sql
SELECT
    SaleDate,
    Amount,
    SUM(Amount) OVER (ORDER BY SaleDate
        ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) AS RowsTotal,
    SUM(Amount) OVER (ORDER BY SaleDate
        RANGE BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) AS RangeTotal
FROM DailySales
ORDER BY SaleDate, Amount;
```

| SaleDate   | Amount | RowsTotal | RangeTotal |
|------------|--------|-----------|------------|
| 2026-12-01 | 100    | 100       | 100        |
| 2026-12-02 | 150    | 250       | 320        |
| 2026-12-02 | 70     | 320       | 320        |
| 2026-12-03 | 50     | 370       | 370        |

Check the `ROWS` column: `100`, `100 + 150 = 250`,
`250 + 70 = 320`, `320 + 50 = 370`. Check the `RANGE`
column: both Dec 2 rows see the whole Dec 2 peer group,
`100 + 150 + 70 = 320`. The grand total is 370 either way.

## The Default Frame Gotcha

When you write `SUM(x) OVER (ORDER BY y)` with no frame
clause, SQL Server does **not** default to `ROWS`. The default
is:

```text
RANGE BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
```

So on data with duplicate ordering keys, a bare `OVER (ORDER
BY ...)` silently gives peer-group totals (320 for both Dec 2
rows) instead of a row-by-row running total. If you want the
strict row-by-row version, always write the `ROWS` frame
explicitly.

## Other Useful Frames

- **Moving average**: `AVG(Amount) OVER (ORDER BY SaleDate
  ROWS BETWEEN 2 PRECEDING AND CURRENT ROW)` — the average
  of the current row and the two before it.
- **Running total up to yesterday**: `ROWS BETWEEN UNBOUNDED
  PRECEDING AND 1 PRECEDING` — excludes the current row.
- **Full partition total on every row**: `SUM(Amount) OVER
  (PARTITION BY Region)` with no `ORDER BY` — the frame is
  the whole partition, so every row shows the group total.

## When to Use It

- Cumulative sales, running balances, and progress-to-target
  figures in reports and dashboards.
- "First date the running total crossed X" — wrap the query
  and filter on the running total.
- Moving averages and other sliding-window metrics, with an
  explicit frame.
- Any per-row cumulative figure where a self-join would be
  O(n^2).

## Trade-Offs

- Window functions need a sort on the `ORDER BY` (and
  `PARTITION BY`) keys; on large tables, index those columns
  or expect a sort operator in the plan.
- `RANGE` with a large peer group can be slower than `ROWS`
  because the engine must hold all peers in memory.
- A running total is order-sensitive by definition — a wrong
  or non-deterministic `ORDER BY` (ties with no tiebreaker)
  gives a wrong or unstable result. Add a tiebreaker key
  (e.g. an ID) when the ordering column is not unique.

## Key Takeaways

- `SUM(Amount) OVER (ORDER BY SaleDate ROWS BETWEEN
  UNBOUNDED PRECEDING AND CURRENT ROW)` gives a row-by-row
  running total; on 100, 150, 50, 200 it yields 100, 250,
  300, 500.
- `ROWS` frames count physical rows; `RANGE` frames count
  peers, so tied rows share one frame (both Dec 2 rows show
  320 in the example, total 370).
- The default frame when `ORDER BY` is present and no frame
  is written is `RANGE BETWEEN UNBOUNDED PRECEDING AND
  CURRENT ROW` — write `ROWS` explicitly when you want the
  strict running total.
- Add `PARTITION BY` to restart the running total per group,
  and a tiebreaker key when the ordering column has
  duplicates.
