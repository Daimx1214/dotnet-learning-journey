# SQL Server Execution Plan Operators

An execution plan is a tree of *operators*. Each operator reads rows from
its children, does one job — seek, scan, join, sort, filter — and passes
rows up to its parent. Reading a plan means reading that tree: start at the
most expensive operator (the highest cost percentage) and ask what it is
doing and why the optimizer chose it.

This note covers the operators themselves. For how to get a plan and the
general slow-query routine, see `sql-execution-plans.md`.

## Seeks vs Scans

Every data-access operator is either a seek or a scan, and the difference
is whether the engine can jump straight to the rows it needs.

- **Index Seek** — walks the B-tree to the first matching key and reads
  only the rows in the requested range. This is what a selective `WHERE`
  clause should produce. A seek on `Orders.CustomerId = 42` reads a
  handful of pages, not the table.
- **Index Scan** — reads every leaf page of the index. Acceptable when the
  query genuinely needs most rows, or the index is narrow and the table is
  small. A scan of a 1,000-row lookup table is noise; a scan of a
  100-million-row fact table is usually the bug.
- **Table Scan** — reads every page of a heap (a table with no clustered
  index). There is no seek path on a heap at all, so any selective filter
  on a heap is a full scan by definition.

A seek degrades into a scan when the predicate cannot use the index: a
function on the column (`WHERE YEAR(CreatedAt) = 2026`), a leading-wildcard
`LIKE '%smith%'`, or an implicit conversion (`varchar` column compared to
an `nvarchar` parameter) all force the engine to inspect every row.

## Key Lookup vs RID Lookup

A nonclustered index contains the key columns plus any `INCLUDE`d columns.
When the query needs a column the index does not cover, the engine must
fetch the full row from the base table — one extra random read per row.

- **Key Lookup** — the base table has a clustered index, so the lookup
  follows the clustering key to the row. One extra page read per row.
- **RID Lookup** — the base table is a heap, so the lookup follows the
  row identifier (file:page:slot) directly to the row.

The arithmetic is what makes lookups dangerous: 10,000 rows needing a
lookup means 10,000 extra page reads (10,000 × 1 page = 10,000 reads on
top of the seek itself). A few hundred lookups are fine; tens of thousands
mean the index should cover the missing columns with `INCLUDE`, or the
query should ask for fewer columns.

```sql
-- Before: the index on (CustomerId) does not cover Total, so every
-- matching row pays a Key Lookup.
SELECT OrderId, Total FROM Orders WHERE CustomerId = 42;

-- After: the lookup disappears — Total is in the index leaf.
CREATE NONCLUSTERED INDEX IX_Orders_CustomerId
    ON Orders (CustomerId) INCLUDE (Total);
```

## Join Operators: Nested Loops, Hash Match, Merge Join

SQL Server has exactly three physical join strategies, and the optimizer
picks by the size and sort order of the two inputs.

### Nested Loops Join

For each row of the outer input, seek into the inner input. Cost grows
with the outer row count: 100 outer rows × an inner seek costing 3
logical reads = 300 logical reads total. Ideal when the outer side is
small and the inner side has a supporting index. Terrible when the outer
side is large — 1,000,000 outer rows × 3 reads = 3,000,000 reads.

```
Outer (100 rows) ──► Index Seek on inner, once per outer row
```

### Hash Match Join

Builds an in-memory hash table from the smaller (build) input, then probes
it once per row of the larger input. No index needed on either side, and
each input is read exactly once — the right choice for large, unsorted
inputs. The risk is memory: if the build side does not fit in the granted
memory, the hash table *spills* to `tempdb` (look for a spill warning on
the operator) and performance falls off a cliff.

### Merge Join

Reads both inputs in key order and walks them together like a zipper.
Requires both sides sorted on the join key — either by an index or by an
explicit Sort operator. When the inputs are already sorted it is the
cheapest join of all; when they are not, the sort cost can exceed the
saving.

| Situation | Best join |
|---|---|
| Small outer input, indexed inner input | Nested Loops |
| Large inputs, neither sorted | Hash Match |
| Both inputs already sorted on the join key | Merge Join |
| Outer input large, inner input unindexed | Hash Match (nested loops would scan per row) |

## Sorts

A **Sort** operator buffers its entire input, orders it, and only then
passes rows up. It is a *blocking* operator: nothing comes out until the
last row goes in. Sorts appear to satisfy `ORDER BY`, to feed a Merge
Join, or to support a Stream Aggregate. The fix is usually an index whose
key order matches the required order, so the rows arrive pre-sorted and
the Sort operator vanishes.

Watch the estimated vs actual rows on a Sort: a sort that was estimated at
100 rows but actually sorted 1,000,000 rows needed a much larger memory
grant, and a grant that large can spill to `tempdb`.

## Spools

A **Spool** operator writes its input rows into `tempdb` and replays them
later — a cache inside the plan. Common kinds:

- **Table Spool / Index Spool** — the optimizer re-uses the spooled rows
  instead of re-reading the source, typically inside Halloween protection
  (an `UPDATE` that might re-read rows it just changed) or a
  self-referential operation.
- **Lazy Spool** — rows are read from the spool on demand; the spool is
  built once and consumed many times, for example when a subtree feeds a
  Nested Loops join's inner side.
- **Eager Spool** — a blocking spool: all rows are written before any are
  returned. Appears in `UPDATE`/`DELETE` plans and in some rewrites of
  `OR` predicates.

Spools are not inherently bad — they trade `tempdb` writes for repeated
reads — but a spool over a large input means the plan is doing extra work
the query shape forced on it. If a spool shows up unexpectedly, look at
the operator above it: something is consuming the same subtree twice.

## Aggregates: Stream vs Hash

- **Stream Aggregate** — requires its input sorted on the grouping key;
  it reads each group in order and emits the aggregate as it goes. Cheap
  when the order is already there, expensive when a Sort must be added.
- **Hash Aggregate** — builds a hash table keyed by the grouping columns.
  No sort needed, but it needs memory, and it can spill to `tempdb` like a
  Hash Match join.

A query that groups by a column with an index on it gets a Stream
Aggregate for free; grouping by an unindexed column gets a Hash Aggregate
or a Sort plus a Stream Aggregate.

## Reading Actual vs Estimated Rows

The single most useful comparison in an actual plan is **Estimated Rows**
vs **Actual Rows** on each operator. When they agree, the optimizer's
model of the data was right. When they diverge, the plan is built on a
wrong guess:

- Actual 1,000,000 rows vs estimated 100 rows: the optimizer picked
  Nested Loops for what turned out to be a large join — it chose the
  wrong join, and a Hash Match would have been far cheaper.
- Actual 5 rows vs estimated 500,000 rows: the optimizer reserved a huge
  memory grant for a sort or hash that never materialised, starving other
  queries.

The usual causes are stale statistics, skewed data (a few values dominate
the column), or parameter sniffing — the plan was compiled for one
parameter value and re-used for a very different one. The fix starts with
`UPDATE STATISTICS`, then checking whether the parameter value at compile
time was representative.

## Worked Example: A Plan That Reads Too Much

```sql
SELECT o.OrderId, o.Total, c.Name
FROM Orders o
JOIN Customers c ON c.CustomerId = o.CustomerId
WHERE o.OrderDate >= '2026-01-01';
```

A healthy plan: Index Seek on `Orders.OrderDate` (say 2,000 matching
rows), Nested Loops into a Clustered Index Seek on `Customers` — 2,000
outer rows × 1 seek ≈ 2,000 lookups, each a single page. Total work is
proportional to the result size.

An unhealthy plan: no index on `OrderDate`, so the engine does a Clustered
Index Scan of all 5,000,000 orders, then a Hash Match against a scan of
`Customers`, then filters 2,000 rows out of 5,000,000. The fix is one
index, not a rewrite:

```sql
CREATE NONCLUSTERED INDEX IX_Orders_OrderDate
    ON Orders (OrderDate) INCLUDE (CustomerId, Total);
```

Verify by comparing `STATISTICS IO` before and after: logical reads on
`Orders` should drop from ~50,000 pages (a full scan) to a few dozen.

## Key Takeaways

- Seeks jump to the rows; scans read everything. A selective filter that
  scans means the predicate cannot use the index — check for functions on
  the column or implicit conversions.
- Key/RID Lookups cost one extra page read per row: 10,000 lookups is
  10,000 extra reads. Cover the missing columns with `INCLUDE` or select
  fewer columns.
- Nested Loops fits a small outer input with an indexed inner side
  (100 rows × 3 reads = 300 reads); Hash Match fits large unsorted
  inputs; Merge Join fits inputs already sorted on the join key.
- Sort, Eager Spool, and Hash Match are blocking or memory-hungry
  operators — check for `tempdb` spill warnings on them.
- When Actual Rows diverge sharply from Estimated Rows, the optimizer
  chose the wrong plan; start with stale statistics and parameter
  sniffing, not with a rewrite.
