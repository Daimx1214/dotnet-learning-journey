# Cartesian Explosion with Multiple Includes in EF Core

When a query eager-loads two or more collections with `Include`,
EF Core joins them into one result set by default — and joins
multiply rows. This row multiplication is called a cartesian
explosion, and it can quietly turn a small query into a huge data
transfer.

## How the Multiplication Happens

```csharp
var orders = await context.Orders
    .Include(o => o.Lines)       // collection
    .Include(o => o.Shipments)   // another collection
    .ToListAsync();
```

SQL has no nested collections, so the join produces every
combination of lines × shipments for each order. With 10 orders,
each having 5 lines and 3 shipments:

```text
Single query : 10 orders x 5 lines x 3 shipments = 150 rows
Split query  : 10 orders + 50 lines + 30 shipments = 90 rows
```

The damage is worse than the row count suggests. In those 150 rows,
each order's columns are repeated 15 times, each line's columns 3
times, and each shipment's 5 times. EF Core deduplicates while
materialising (identity resolution), so the object graph is correct
— but the database sent, and the client read, far more bytes than
the data actually contains. Add a third collection and the
multiplication compounds again.

Note that including a reference navigation, or a collection plus
its nested collection (`ThenInclude`), does not explode this way;
the problem is specifically sibling collections at the same level.

## AsSplitQuery

`AsSplitQuery()` tells EF Core to run one query per collection
instead of one giant join:

```csharp
var orders = await context.Orders
    .Include(o => o.Lines)
    .Include(o => o.Shipments)
    .AsSplitQuery()
    .ToListAsync();
```

That produces three queries (orders, lines, shipments) and exactly
the 90 rows of real data. EF Core can also be configured to split
by default for a context via
`UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)`.

## Trade-Offs of Split Queries

- **Extra round trips:** one query per collection. On a high-latency
  connection, three small queries can be slower than one fat one.
- **Consistency:** the queries run one after another, so concurrent
  writes between them can produce a graph that never existed at a
  single instant (a line whose order was just deleted, counts that
  disagree). Wrap in a transaction with snapshot/repeatable-read
  isolation if that matters.
- **Ordering:** split queries need a deterministic ordering on the
  root query to match children to parents reliably; EF Core adds
  ordering by key where needed, which can change result order.

## When a Single Query Still Wins

With small collections the explosion is trivial: 10 orders with
2 lines and 2 shipments is 40 rows versus 50 split — the single
query wins on round trips. Single query is also the right default
when only one collection is included, and when the result is
projected into a DTO with `Select`, since projections do not join
collections the same way. Reach for `AsSplitQuery` when sibling
collections are large, when you see EF Core's cartesian-explosion
warning in the logs, or when profiling shows huge row counts for a
modest object graph.

## Key Takeaways

- Including two sibling collections joins them multiplicatively:
  10 × 5 × 3 = 150 rows for data that is really 90 rows.
- `AsSplitQuery()` runs one query per collection, sending each row
  once, at the cost of extra round trips.
- Split queries can observe inconsistent data under concurrent
  writes unless wrapped in an appropriate transaction.
- For small collections or a single `Include`, the default single
  query is usually faster — measure before switching.
