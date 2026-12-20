# SQL EXCEPT and INTERSECT Set Operations

`EXCEPT` and `INTERSECT` combine two query results as sets. `A EXCEPT B`
returns rows that are in `A` but not in `B`; `A INTERSECT B` returns rows
present in both. They sit alongside `UNION` and are handy for questions like
"customers who ordered in 2025 but not in 2026" or "products sold in both
regions".

## Basic Examples

```sql
-- Customers who bought in 2025 but not in 2026
SELECT CustomerId FROM Orders WHERE YEAR(OrderDate) = 2025
EXCEPT
SELECT CustomerId FROM Orders WHERE YEAR(OrderDate) = 2026;

-- Products sold in both the North and South regions
SELECT ProductId FROM Sales WHERE Region = 'North'
INTERSECT
SELECT ProductId FROM Sales WHERE Region = 'South';
```

Both sides must return the same number of columns, and corresponding columns
must have compatible types. Column names in the result come from the first
query. An `ORDER BY` may appear only once, at the very end, and refers to the
output columns.

## Distinct Semantics

Like `UNION` (but unlike `UNION ALL`), `EXCEPT` and `INTERSECT` eliminate
duplicates. If a customer placed five orders in 2025 and none in 2026, they
appear exactly once in the `EXCEPT` result. This is set behaviour: the
inputs are treated as sets of distinct rows before the operation runs.

SQL Server does **not** support `EXCEPT ALL` or `INTERSECT ALL` (the
multiset variants that keep duplicate counts, available in some other
databases such as PostgreSQL). If you need duplicate-aware differences in
SQL Server, use `ROW_NUMBER()` pairing or a `GROUP BY` count comparison.

## NULL Handling

Set operations treat `NULL` values as equal to each other for comparison
purposes — the opposite of the `=` operator, where `NULL = NULL` is unknown.
So if both sides contain a row `(1, NULL)`, `INTERSECT` keeps it and
`EXCEPT` removes it. This matches `DISTINCT` and `GROUP BY` behaviour and
is a common source of surprise when rewriting with joins.

## Contrast with NOT EXISTS and Joins

```sql
-- Equivalent-ish, but keeps duplicates and needs NULL care
SELECT DISTINCT a.CustomerId
FROM Orders a
WHERE YEAR(a.OrderDate) = 2025
  AND NOT EXISTS (
      SELECT 1 FROM Orders b
      WHERE b.CustomerId = a.CustomerId
        AND YEAR(b.OrderDate) = 2026
  );
```

| Aspect | EXCEPT / INTERSECT | NOT EXISTS / JOIN |
|--------|--------------------|-------------------|
| Duplicates | Removed automatically | Kept unless `DISTINCT` added |
| NULL comparison | NULLs considered equal | `=` never matches NULL |
| Extra columns | Only compared columns returned | Can return any columns from A |
| Readability | Short, intent is obvious | More flexible, more verbose |

Choose set operations when you only need the compared columns and want
distinct rows. Choose `NOT EXISTS` when you need other columns from the
left side, or when duplicates must be preserved. Avoid `NOT IN` for the
anti-join pattern: a single `NULL` in the subquery makes `NOT IN` return
no rows at all.

## Precedence

`INTERSECT` binds more tightly than `EXCEPT` and `UNION`, which are
evaluated left to right at the same level. Use parentheses to make mixed
expressions explicit rather than relying on precedence rules.

```sql
(SELECT Id FROM A EXCEPT SELECT Id FROM B)
INTERSECT
SELECT Id FROM C;
```

## Key Takeaways

- `EXCEPT` = in A but not B; `INTERSECT` = in both; both return distinct rows.
- Both sides need the same column count and compatible types; names come
  from the first query.
- `NULL`s are treated as equal, unlike with `=` — remember this when
  rewriting as joins.
- SQL Server has no `EXCEPT ALL` / `INTERSECT ALL`; duplicates are always
  collapsed.
- Prefer `NOT EXISTS` when you need extra columns or duplicates; never use
  `NOT IN` where NULLs can appear.
