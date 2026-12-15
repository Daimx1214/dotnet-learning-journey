# Sargable Predicates: Writing WHERE Clauses That Use Indexes

A predicate is *sargable* (Search ARGument ABLE) when the optimizer can
use it to seek into an index instead of scanning every row. The most
common way to destroy sargability is wrapping the indexed column in a
function or conversion, because the index stores raw column values, not
function results.

## Functions on the column kill the seek

```sql
-- Not sargable: YEAR() applied to every row's OrderDate
SELECT * FROM Orders
WHERE YEAR(OrderDate) = 2026;
```

The index on `OrderDate` cannot answer "where does YEAR(OrderDate)
equal 2026?" directly, so SQL Server scans. Rewrite as a range on the
bare column:

```sql
-- Sargable: half-open range, index seek
SELECT * FROM Orders
WHERE OrderDate >= '2026-01-01'
  AND OrderDate <  '2027-01-01';
```

The half-open form (`>=` start, `<` next period) is correct for any
time precision, unlike `BETWEEN ... '2026-12-31 23:59:59'`, which misses
values with fractional seconds after that instant. The same rewrite
applies to `MONTH`, `DATEPART`, `CAST(OrderDate AS date) = @day`
(becomes a one-day range), and arithmetic like `WHERE Price * 1.1 > 100`
(move the math to the constant side: `WHERE Price > 100 / 1.1`).

## CAST and conversions on the column

```sql
-- Not sargable
WHERE CAST(CustomerId AS varchar(10)) = '12345'

-- Sargable: convert the constant instead
WHERE CustomerId = 12345
```

Any `CAST`/`CONVERT` around the column forces per-row evaluation. Put
conversions on the parameter or literal side, where they run once.

## Implicit conversion: the silent scan

Type mismatch between column and parameter causes an implicit conversion,
and if the conversion is applied to the column side, the seek is lost.
The classic case: the column is `varchar` but the parameter arrives as
`nvarchar` (the default for .NET strings in many data-access paths).
`nvarchar` has higher type precedence, so SQL Server converts every
`varchar` column value to `nvarchar` for comparison, and the index on
that column can no longer be seeked.

```sql
-- Code column is varchar(20); @code sent as nvarchar -> scan
WHERE Code = @code

-- Fixes: make the parameter varchar, or declare it explicitly
WHERE Code = CAST(@code AS varchar(20))
```

Casting the parameter is safe because it converts one value, not the
column. Better still, match parameter types to column types in the data
access layer (for example `SqlDbType.VarChar` with a size). The reverse
direction is fine: a `varchar` parameter against an `nvarchar` column
converts the parameter, preserving the seek. In execution plans, look
for `CONVERT_IMPLICIT` wrapped around a column name as the warning sign.

## Leading-wildcard LIKE

```sql
WHERE Name LIKE 'Ayesha%'   -- sargable: prefix known, seek possible
WHERE Name LIKE '%Ayesha%'  -- not sargable: no known prefix
```

An index is sorted by the whole value, so a known prefix defines a
contiguous range. A leading `%` (or `_`) means matches can start
anywhere, forcing a scan. For true substring search, use a full-text
index rather than fighting the B-tree.

## Other sargability breakers

- `WHERE ISNULL(Status, 'New') = 'New'` wraps the column; rewrite as
  `WHERE Status = 'New' OR Status IS NULL`.
- `WHERE OrderDate + 30 > GETDATE()` does arithmetic on the column;
  rewrite as `WHERE OrderDate > DATEADD(day, -30, GETDATE())`.
- `OR` across different columns often prevents a single seek; sometimes
  `UNION ALL` of two seekable branches is faster, but check the plan,
  since the optimizer can occasionally handle `OR` with index union.

## Pitfalls

- Sargable does not guarantee a seek: if the predicate matches a large
  fraction of the table, a scan may genuinely be cheaper and chosen.
- Statistics and parameter sniffing also affect plan choice; sargability
  is necessary, not sufficient.
- Verify with the actual execution plan: look for Index Seek with seek
  predicates, not Index Scan with a residual predicate.

## Key Takeaways

- Keep indexed columns bare in predicates: no functions, casts, or
  arithmetic on the column side.
- Rewrite date-part filters as half-open ranges and match parameter
  types to column types to avoid implicit conversion on the column.
- Prefix `LIKE` can seek; leading-wildcard `LIKE` cannot.
