# SQL Server TRY_CONVERT and TRY_CAST

`CAST` and `CONVERT` raise an error when a value cannot be converted,
which aborts the whole statement. `TRY_CAST` and `TRY_CONVERT` return
`NULL` instead, which makes them the safe tool for cleaning dirty
imported data.

## Basic use

```sql
SELECT
    TRY_CAST('2026-12-11' AS date)      AS GoodDate,
    TRY_CAST('not-a-date' AS date)      AS BadDate,   -- NULL
    TRY_CONVERT(int, '42')              AS GoodInt,
    TRY_CONVERT(int, '4.2')             AS BadInt;    -- NULL
```

Note the argument order: `TRY_CAST(value AS type)` follows `CAST`,
while `TRY_CONVERT(type, value [, style])` follows `CONVERT` and so
accepts a style number for dates and numbers.

## Cleaning an import

A common pattern is to load raw text into a staging table, then split
rows into valid and rejected using `TRY_CONVERT` in a `WHERE` clause.

```sql
INSERT INTO Orders (Id, OrderDate, Amount)
SELECT Id,
       TRY_CONVERT(date, OrderDateText, 23),  -- yyyy-mm-dd
       TRY_CONVERT(decimal(12,2), AmountText)
FROM StagingOrders
WHERE TRY_CONVERT(date, OrderDateText, 23) IS NOT NULL
  AND TRY_CONVERT(decimal(12,2), AmountText) IS NOT NULL;
```

Rows that fail are then reported from the staging table with the
inverse predicate, instead of being silently dropped.

## NULL is ambiguous

`TRY_CAST(NULL AS int)` is `NULL`, and so is a failed conversion, so
you cannot distinguish "missing" from "invalid" from the result
alone. If that distinction matters, test the source for `NULL`
separately:

```sql
CASE
    WHEN AmountText IS NULL THEN 'missing'
    WHEN TRY_CONVERT(decimal(12,2), AmountText) IS NULL THEN 'invalid'
    ELSE 'ok'
END
```

## Pitfalls and complexity

- Some conversions never fail but silently truncate, for example
  casting a long string to `varchar(3)`; TRY_ does not protect you.
- `TRY_CAST` to a type with a style-dependent format (dates) uses
  session settings; prefer `TRY_CONVERT` with an explicit style.
- Wrapping an indexed column in `TRY_CONVERT` in a `WHERE` clause
  prevents index seeks; convert the parameter side instead, or store
  clean typed data.
- Overflow (a huge number into `int`) returns `NULL`, not an error,
  which can hide genuine data problems if you never check rejects.

## Key Takeaways

- `TRY_CAST` / `TRY_CONVERT` return `NULL` on failure instead of
  aborting the statement.
- `TRY_CONVERT` takes a style argument; use it for dates.
- `NULL` result means missing OR invalid; test the source to tell.
- Always audit the rejected rows; silent `NULL`s are data loss.
