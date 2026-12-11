# SQL Server GENERATE_SERIES

`GENERATE_SERIES` (SQL Server 2022+) returns a one-column table of
numbers from a start to a stop value with an optional step. It
replaces the recursive CTE and tally-table tricks people used to
manufacture rows that do not exist in any table.

## Basic use

```sql
SELECT value
FROM GENERATE_SERIES(1, 10);        -- 1..10

SELECT value
FROM GENERATE_SERIES(0, 100, 25);   -- 0, 25, 50, 75, 100

SELECT value
FROM GENERATE_SERIES(10, 1, -3);    -- 10, 7, 4, 1
```

The step defaults to 1. A positive step with start greater than stop
(or a negative step the other way) returns no rows, and a step of 0
is an error. Arguments can be `tinyint`, `smallint`, `int`, `bigint`,
or decimal types, and the result type follows the inputs.

## Filling missing dates

The classic use is a complete date spine for reporting, so days with
no orders still appear with zero.

```sql
SELECT DATEADD(day, s.value, @StartDate) AS Day,
       COUNT(o.Id) AS Orders
FROM GENERATE_SERIES(0, 30) AS s
LEFT JOIN Orders AS o
  ON o.OrderDate = DATEADD(day, s.value, @StartDate)
GROUP BY s.value
ORDER BY Day;
```

## Expanding ranges

It also expands a stored range into one row per unit, for example
splitting a booking into nights:

```sql
SELECT b.Id, DATEADD(day, s.value, b.CheckIn) AS Night
FROM Bookings AS b
CROSS APPLY GENERATE_SERIES(0, DATEDIFF(day, b.CheckIn, b.CheckOut) - 1) AS s;
```

`CROSS APPLY` is needed because the series bounds depend on each row.

## Pitfalls and complexity

- On older versions (pre-2022, or compatibility level below 160) the
  function is unavailable; a tally table or recursive CTE is the
  fallback. Recursive CTEs need `OPTION (MAXRECURSION ...)` past 100.
- The output column is named `value`; alias it for clarity.
- Huge series are still huge: `GENERATE_SERIES(1, 100000000)` will
  happily try to produce a hundred million rows.
- It generates numbers only; dates and strings need `DATEADD` or
  similar arithmetic on top.

## Key Takeaways

- `GENERATE_SERIES(start, stop [, step])` manufactures a number
  column without a tally table.
- Date spines and range expansion are the two everyday uses.
- Use `CROSS APPLY` when bounds come from another table's columns.
- Requires SQL Server 2022+ / compatibility level 160.
