# SQL Server PERCENTILE_CONT vs PERCENTILE_DISC

`PERCENTILE_CONT` and `PERCENTILE_DISC` (SQL Server 2012+) compute a percentile value within a group of rows. The difference is interpolation: `PERCENTILE_CONT` (continuous) interpolates between values and can return a number that does not exist in the data, while `PERCENTILE_DISC` (discrete) always returns an actual value from the column.

## Syntax

Both are window functions with a `WITHIN GROUP` clause for the ordering and an `OVER` clause for partitioning:

```sql
SELECT
    PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY Salary)
        OVER (PARTITION BY DepartmentId) AS MedianCont,
    PERCENTILE_DISC(0.5) WITHIN GROUP (ORDER BY Salary)
        OVER (PARTITION BY DepartmentId) AS MedianDisc
FROM Employees;
```

The argument is the percentile as a fraction between 0 and 1, so `0.5` is the median and `0.9` is the 90th percentile. The `OVER` clause is required even when there is no partitioning — write `OVER ()` for a single group over the whole result.

## Worked Example

Take the values 10, 20, 30, 40 and ask for the median (0.5):

- `PERCENTILE_CONT(0.5)` = **25**. With 4 values, the median position falls halfway between the 2nd value (20) and the 3rd (30), so it interpolates: 20 + 0.5 × (30 − 20) = 25. The result type is `float`.
- `PERCENTILE_DISC(0.5)` = **20**. It returns the first value whose cumulative distribution reaches 0.5. The cumulative shares are 10 → 0.25, 20 → 0.50, 30 → 0.75, 40 → 1.00, so 20 is the first value at or past 0.5. The result keeps the column's data type.

```sql
SELECT DISTINCT
    PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY v) OVER () AS MedianCont, -- 25
    PERCENTILE_DISC(0.5) WITHIN GROUP (ORDER BY v) OVER () AS MedianDisc  -- 20
FROM (VALUES (10), (20), (30), (40)) AS t(v);
```

`DISTINCT` is there because window functions repeat the result on every row of the partition; without it you get four identical rows.

## Choosing Between Them

Use `PERCENTILE_CONT` for measurements where an interpolated value is meaningful — median salary, p95 response time — and it matches how statistics tools define percentiles. Use `PERCENTILE_DISC` when the answer must be a real observed value, for example "the salary at the median" for an actual employee band, or when the column is not numeric-interpolatable in a meaningful way.

## Comparison with NTILE

`NTILE(n)` is a different tool: it splits ordered rows into `n` roughly equal buckets and labels each row with its bucket number. `NTILE(4)` tells you which quartile a row falls in, but it does not give you the quartile boundary values. To report "the 75th percentile salary is X", you need `PERCENTILE_CONT(0.75)` or `PERCENTILE_DISC(0.75)`, not `NTILE`.

## Percentiles per Group

Because these are window functions, one query can return several percentiles per group — for example median and p90 salary per department:

```sql
SELECT DISTINCT
    DepartmentId,
    PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY Salary)
        OVER (PARTITION BY DepartmentId) AS MedianSalary,
    PERCENTILE_CONT(0.9) WITHIN GROUP (ORDER BY Salary)
        OVER (PARTITION BY DepartmentId) AS P90Salary
FROM Employees;
```

Each `OVER (PARTITION BY ...)` computes within its own department, and `DISTINCT` collapses the repeated per-row results to one row per department. This is the standard way to report "typical" and "high-end" values together, since a plain average is easily skewed by outliers.

## Pitfalls

- Forgetting `OVER ()` is a syntax error; these functions cannot be used like plain aggregates with `GROUP BY`.
- `PERCENTILE_CONT` returns `float`, so exact equality comparisons against integers can surprise; cast or round for display.
- NULLs in the ordered column are ignored for the calculation.
- The percentile argument must be a constant between 0 and 1 — it cannot come from a column.

## Key Takeaways

- `PERCENTILE_CONT` interpolates (median of 10, 20, 30, 40 is 25); `PERCENTILE_DISC` returns an existing value (20).
- Syntax: `PERCENTILE_CONT(p) WITHIN GROUP (ORDER BY col) OVER (PARTITION BY ...)`, with `OVER ()` for one group.
- Results repeat per row — add `DISTINCT` or aggregate when you want one row per partition.
- `NTILE` buckets rows; it does not compute percentile values.
