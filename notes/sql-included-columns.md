# INCLUDE Columns in Nonclustered Indexes

A nonclustered index stores its key columns in the B-tree, and
every leaf entry also carries the clustered key (or the row
identifier for a heap) so SQL Server can look up the full row.
When a query needs a column that is not in the index, the engine
does a **key lookup** — one random I/O per row — back to the
table. `INCLUDE` adds extra columns to the leaf level only, so
the query can be answered from the index alone: a **covering
index**.

## Key vs Included Columns

**Key columns** are part of the B-tree structure: they are sorted,
they support seeks and range scans, and they can be used in
`ORDER BY` without a sort. **Included columns** live only in the
leaf pages: they are not sorted, they cannot be sought on, and
they exist only so the index covers more queries.

```sql
-- CustomerId is the seek key; OrderDate supports a range filter;
-- TotalAmount and Status are only returned, so they are INCLUDED.
CREATE NONCLUSTERED INDEX IX_Orders_CustomerDate
ON Sales.Orders (CustomerId, OrderDate)
INCLUDE (TotalAmount, Status);
```

Rule of thumb: a column belongs in the key if it appears in a
`WHERE`, `JOIN`, or `ORDER BY` clause; it belongs in `INCLUDE`
if it only appears in the `SELECT` list.

## Worked Example

A dashboard query lists recent orders for one customer:

```sql
SELECT OrderId, OrderDate, TotalAmount, Status
FROM Sales.Orders
WHERE CustomerId = 42 AND OrderDate >= '2026-11-01';
```

Without the included columns, the plan seeks on `CustomerId`
and then performs a key lookup for `TotalAmount` and `Status`
on every matching row — for a customer with 800 orders, that is
800 random reads. With `IX_Orders_CustomerDate` above, the plan
is a single index seek: the leaf pages hold every column the
query needs, so there is no lookup at all. The clustered key
(`OrderId`) is already in every leaf entry automatically, so it
never needs to be included.

The same index also serves a second query that filters on
`CustomerId` and returns only `TotalAmount`, because a covering
index covers any query whose columns are a subset of its key
plus included columns.

## Size Trade-Offs

Included columns are not free. Every included column widens
every leaf entry, which means:

- **More pages.** An index with three wide included columns can
  be twice the size of one without them, so range scans read
  more pages and the buffer pool holds fewer of them.
- **Slower writes.** Every `INSERT`, `UPDATE`, or `DELETE` on
  the table must maintain the index, and wider rows cost more
  log and I/O. Updating an included column rewrites the leaf
  entry just as updating a key column would.
- **Slower maintenance.** Rebuilds and reorganizes take longer
  on a wider index.

Do not include `VARCHAR(MAX)`, `NVARCHAR(MAX)`, or other LOB
columns — they cannot be included (LOB data is stored
off-row), and a wide `VARCHAR(500)` that is rarely selected
costs more than the occasional key lookup it saves. A good
covering index covers the queries that run most often; covering
every conceivable query turns the index into a second copy of
the table.

## When Not to Include

- The column is rarely selected: the lookup cost is paid only
  when the column is actually requested.
- The column is very wide or changes constantly: maintenance
  cost outweighs the saved lookups.
- The index is on a write-heavy table: each included column
  adds write overhead to every modification.

## Key Takeaways

- `INCLUDE` adds columns to the leaf level only, creating a
  covering index that answers a query without a key lookup.
- Key columns support seeks, ranges, and ordering; included
  columns only supply values to the `SELECT` list.
- In the worked example, including `TotalAmount` and `Status`
  turns 800 key lookups for one customer's orders into a single
  index seek.
- The clustered key is already in every leaf entry, so it never
  needs to be included.
- Included columns widen the index, slow writes and
  maintenance, and cannot be LOB types — cover the frequent
  queries, not every conceivable one.
