# GREATEST and LEAST in SQL Server 2022

`GREATEST` and `LEAST` return the largest or smallest value from a
list of expressions in the same row — the row-wise counterpart of
the `MAX` and `MIN` aggregates. They arrived in SQL Server 2022 (and
Azure SQL) and replace nested `CASE` expressions comparing columns.

## Basic Use

```sql
SELECT GREATEST(10, 4, 7) AS Biggest,   -- 10
       LEAST(10, 4, 7)    AS Smallest;  -- 4
```

Each function takes 1 to 254 arguments. Typical uses are clamping
a value (`LEAST(discount, 30)`) and picking the earliest/latest date:

```sql
SELECT ProductId,
       LEAST(SellStartDate, DiscontinuedDate, ModifiedDate)
           AS EarliestDate
FROM dbo.Products;
```

## NULL Handling

This differs between engines. In SQL Server, `NULL` arguments are
ignored if at least one argument is not `NULL`; the result is `NULL`
only when every argument is `NULL`:

```sql
SELECT GREATEST(10, NULL, 4) AS A,          -- 10
       LEAST(NULL, 7)        AS B,          -- 7
       GREATEST(CAST(NULL AS int),
                CAST(NULL AS int)) AS C;    -- NULL
```

So `LEAST(SellStartDate, DiscontinuedDate)` still returns a date for
never-discontinued products. Do not port this blindly: MySQL's
`GREATEST` returns `NULL` if any argument is `NULL`.

## Type Precedence

All arguments convert to the highest-precedence data type among
them, which is also the return type. For numeric types, the scale
comes from the highest-precedence argument (largest scale on ties):

```sql
SELECT GREATEST(10, 2.5);              -- 10.0 (decimal, scale 1)
SELECT LEAST('6.62', 3.1415, N'7');   -- 3.1415
```

In the second example `decimal` outranks both `varchar` and
`nvarchar`, so the strings are converted to numbers before the
comparison. Character comparisons follow collation precedence, and
some types cannot be compared at all: `varchar(max)` /
`nvarchar(max)` values over 8,000 bytes, `xml`, `text`, `image`,
`geometry`, and `geography` are unsupported.

## The Pre-2022 Workarounds

Before SQL Server 2022 the reliable pattern unpivoted the values
with `VALUES` and aggregated them. Because `MAX` and `MIN` also
ignore `NULL`s, its NULL behaviour matches the new functions:

```sql
SELECT (SELECT MAX(v)
        FROM (VALUES (@a), (@b), (@c)) AS t(v)) AS Biggest;
```

The tempting `CASE` version does not match: with `@a = NULL` and
`@b = 4`, `CASE WHEN @a >= @b THEN @a ELSE @b END` evaluates the
unknown comparison as false and returns 4 — which happens to be
right here, but `CASE WHEN @a >= @b THEN @b ELSE @a END` for the
minimum would return `NULL` instead of 4. The `VALUES` form avoids
that trap and still works on older versions.

## Pitfalls and When to Use

- These are scalar functions over one row's expressions, not
  aggregates; for the maximum across rows use `MAX`.
- Mixed types convert silently. `GREATEST('10', 9)` compares
  numbers, not strings, because `int` outranks `varchar` — cast
  explicitly when the intended comparison is not obvious.
- Conversion can fail at runtime if a string argument is not a
  valid number or date.
- Check the target version before using them in shared scripts;
  they need SQL Server 2022 or Azure SQL.

## Key Takeaways

- `GREATEST` / `LEAST` pick the extreme of 1–254 expressions in
  one row.
- `NULL` arguments are ignored unless all arguments are `NULL`
  (unlike MySQL).
- Arguments convert to the highest-precedence type, which is also
  the return type.
- The pre-2022 equivalent is `MAX`/`MIN` over a `VALUES` list,
  which shares the same NULL behaviour.
- Hand-written `CASE` comparisons are where NULL bugs creep in.
