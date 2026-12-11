# SQL Server APPROX_COUNT_DISTINCT

`COUNT(DISTINCT col)` over a huge table forces the engine to sort or
hash every value to eliminate duplicates. `APPROX_COUNT_DISTINCT`
(SQL Server 2019+) estimates the same number with a HyperLogLog
sketch, using a small fixed amount of memory and usually finishing
much faster.

## Basic use

```sql
SELECT APPROX_COUNT_DISTINCT(CustomerId) AS ApproxCustomers
FROM Orders;

SELECT Region,
       APPROX_COUNT_DISTINCT(CustomerId) AS ApproxCustomers
FROM Orders
GROUP BY Region;
```

The result is a `bigint` estimate. Microsoft documents an error rate
of up to about 2% with roughly 97% probability, which is plenty for
dashboards and capacity questions.

## When the estimate is the right tool

Use it for "roughly how many distinct users / devices / IPs" over
billions of rows, for data-profiling a new table, and for deciding
whether a column is high-cardinality before designing an index.
Do not use it where the number must reconcile: billing, audit,
"exactly how many customers bought X" in a report someone signs.

## How HyperLogLog works, briefly

Each value is hashed; the sketch records, per bucket, the longest run
of leading zeros seen in hashes routed there. Longer runs are rarer,
so their length estimates how many distinct values must have been
seen. Buckets are combined with a harmonic-mean estimator. Memory is
fixed regardless of input size, and sketches can be merged, which is
why the same idea appears in Redis `PFCOUNT` and BigQuery
`APPROX_COUNT_DISTINCT`.

## Pitfalls and complexity

- Small counts are still estimates; for a table with 50 rows just use
  `COUNT(DISTINCT ...)`.
- The estimate is not deterministic across runs in the sense of an
  exact answer, so two dashboards can disagree slightly.
- It counts distinct non-NULL values, like `COUNT(DISTINCT)`; NULLs
  are ignored.
- It does not support `DISTINCT` inside or multiple columns; for a
  composite key, hash the columns together first, e.g.
  `APPROX_COUNT_DISTINCT(HASHBYTES('SHA2_256', ...))` with care for
  collisions and types.

## Key Takeaways

- `APPROX_COUNT_DISTINCT` trades up to ~2% error for large speed and
  memory wins on big tables.
- It is a HyperLogLog sketch: fixed memory, mergeable, approximate.
- Perfect for dashboards and profiling; wrong for billing or audit.
- NULLs are ignored, matching `COUNT(DISTINCT)`.
