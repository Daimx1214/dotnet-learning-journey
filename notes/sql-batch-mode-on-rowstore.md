# SQL Server Batch Mode on Rowstore

Batch mode is a query execution engine that processes rows in batches of up to 900 at a time using vectorised operations, instead of the traditional row-by-row iterator model. It originally required a columnstore index. Batch mode on rowstore, part of Intelligent Query Processing in SQL Server 2019, brings that execution mode to ordinary rowstore (B-tree) tables with no columnstore index at all.

## Requirements

- SQL Server 2019 or later (in 2019 this was an Enterprise-edition feature; it is also available in Azure SQL Database).
- Database compatibility level 150 or higher:

```sql
ALTER DATABASE SalesDb SET COMPATIBILITY_LEVEL = 150;
```

No index changes, no query hints, and no code changes are needed — the optimiser decides per query.

## When It Kicks In

The optimiser only considers batch mode for analytic-style work where it pays off: large scans feeding aggregates, joins, and sorts over many rows. Heuristics look at table size (row count and data size) and the shape of the plan; small OLTP point lookups and tiny tables stay in row mode, because batch setup overhead would cost more than it saves. A typical beneficiary:

```sql
SELECT Region, SUM(Amount) AS Total
FROM dbo.Orders          -- large rowstore table, no columnstore index
WHERE OrderDate >= '20260101'
GROUP BY Region;
```

Operators such as Hash Match (aggregate/join), Filter, and Sort can then run in batch mode even though the underlying table is a plain clustered index.

## How to Check Whether It Was Used

In an actual execution plan, batch-capable operators show an **Execution Mode** property of `Batch` instead of `Row`. At the statement level, the plan XML contains the property `BatchModeOnRowStoreUsed="true"` when batch mode was used on rowstore data:

```sql
SET STATISTICS XML ON;
-- run the analytic query, then inspect the plan XML
SET STATISTICS XML OFF;
```

This is the reliable check: if the property is absent or false, the query ran in row mode (too small, wrong shape, or compatibility level too low).

## Relation to Memory Grant Feedback

Batch mode on rowstore is one of several Intelligent Query Processing features, and it interacts with the others. Batch-mode hash joins and aggregates consume memory grants, and memory grant feedback (rowstore feedback arrived in SQL Server 2019, also at compatibility level 150) adjusts the grant on subsequent executions if the previous run spilled to tempdb or over-reserved memory. Adaptive joins likewise depend on batch mode — batch mode on rowstore is what lets them apply to rowstore tables too. In short: batch mode is the execution engine; grant feedback and adaptive joins are plan-time/runtime adaptations built on top of it.

## Turning It Off

If a workload regresses, the feature can be disabled per database without dropping the compatibility level:

```sql
ALTER DATABASE SCOPED CONFIGURATION SET BATCH_MODE_ON_ROWSTORE = OFF;
```

## Pitfalls

- Raising the compatibility level to 150 enables several IQP features at once, not just this one; test the workload, and use Query Store to pin plans that regress.
- Batch mode helps scans and aggregates, not seeks: a query doing millions of singleton lookups gains nothing.
- The optimiser's size heuristics mean the same query may run in row mode on a small dev copy and batch mode in production — verify with production-scale data.
- Some operators and data types are not batch-capable and force parts of the plan back to row mode.

## Key Takeaways

- Batch mode on rowstore (SQL Server 2019+, compatibility level 150) runs analytic queries in vectorised batch mode without a columnstore index.
- The optimiser chooses it automatically for large scans, aggregates, and joins; OLTP lookups stay in row mode.
- Confirm usage via the operator Execution Mode property or `BatchModeOnRowStoreUsed` in plan XML.
- It underpins other IQP features such as adaptive joins and works alongside memory grant feedback.
