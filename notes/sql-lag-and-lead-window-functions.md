# SQL LAG and LEAD Window Functions

`LAG` and `LEAD` let a row look at a value from a previous or next row in a
defined order, without a self-join. They are window functions, so every input
row still produces one output row — unlike `GROUP BY`, nothing is collapsed.
The classic use is comparing a value with its predecessor: month-over-month
sales, price changes, gaps between events, or "days since last order".

## Basic Syntax

```sql
LAG (value_expression [, offset [, default]]) OVER (
    [PARTITION BY partition_expression, ...]
    ORDER BY sort_expression [ASC | DESC]
)
```

`LEAD` has the identical shape and looks forward instead of backward. The
`ORDER BY` inside `OVER` is mandatory, because "previous" is meaningless
without an ordering. It is independent of any outer `ORDER BY` on the query.

- `offset` — how many rows back (or forward) to look. Default is `1`.
- `default` — value returned when that row does not exist. Default is `NULL`.
- `PARTITION BY` — restarts the window for each group; the first row of each
  partition has no predecessor inside its partition.

## Month-over-Month Example

```sql
SELECT
    MonthStart,
    Revenue,
    LAG(Revenue) OVER (ORDER BY MonthStart) AS PrevRevenue,
    Revenue - LAG(Revenue) OVER (ORDER BY MonthStart) AS Change,
    100.0 * (Revenue - LAG(Revenue) OVER (ORDER BY MonthStart))
          / LAG(Revenue) OVER (ORDER BY MonthStart) AS ChangePct
FROM MonthlySales
ORDER BY MonthStart;
```

With revenues Jan = 1000, Feb = 1200, Mar = 900:

| Month | Revenue | PrevRevenue | Change | ChangePct |
|-------|---------|-------------|--------|-----------|
| Jan   | 1000    | NULL        | NULL   | NULL      |
| Feb   | 1200    | 1000        | +200   | +20.00    |
| Mar   | 900     | 1200        | -300   | -25.00    |

The first row gets `NULL` because there is no previous month. Arithmetic on
`NULL` stays `NULL`, which is usually what you want — inventing a 0% change
for January would be a lie.

## Offset and Default Arguments

```sql
-- Revenue from 12 months ago (same month last year)
LAG(Revenue, 12) OVER (ORDER BY MonthStart) AS RevenueLastYear

-- Treat a missing predecessor as 0 instead of NULL
LAG(Revenue, 1, 0) OVER (ORDER BY MonthStart) AS PrevOrZero

-- Next row's value; 0 if this is the last row
LEAD(Revenue, 1, 0) OVER (ORDER BY MonthStart) AS NextOrZero
```

Use a default only when the substitute is genuinely meaningful. For change
calculations `NULL` is more honest; for "previous balance, or 0 at account
opening" a default of 0 is correct.

## PARTITION BY Resets the Window

```sql
SELECT
    CustomerId,
    OrderDate,
    Total,
    LAG(OrderDate) OVER (
        PARTITION BY CustomerId
        ORDER BY OrderDate
    ) AS PreviousOrderDate
FROM Orders;
```

Here each customer's first order gets `NULL`, even though other customers'
orders come before it in the table. Without `PARTITION BY`, the "previous"
row would leak across customers and produce nonsense gaps.

## Gotchas

- Ties in the `ORDER BY` make "previous" nondeterministic. Add a tiebreaker
  such as a primary key: `ORDER BY OrderDate, OrderId`.
- Window functions run after `WHERE`, `GROUP BY`, and `HAVING`, so you cannot
  filter on a `LAG` result in the same query's `WHERE`. Wrap it in a CTE or
  subquery and filter outside.
- `LAG` sees only rows that survived the `WHERE` clause. Filtering out
  cancelled orders changes what "previous order" means.

## Key Takeaways

- `LAG`/`LEAD` read values from neighbouring rows without a self-join and
  without collapsing rows.
- The `OVER (ORDER BY ...)` clause defines "previous" and "next"; add a
  tiebreaker for deterministic results.
- `offset` looks further away; `default` replaces the `NULL` at the edges.
- `PARTITION BY` restarts the comparison per group, preventing values from
  leaking across groups.
- Filter on window results in an outer query or CTE, not in `WHERE`.
