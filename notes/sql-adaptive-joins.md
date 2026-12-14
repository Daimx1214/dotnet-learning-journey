# SQL Server Adaptive Joins

Choosing between a hash join and a nested loops join is one of the optimiser's hardest calls, because it depends on how many rows actually flow out of the outer input — and cardinality estimates can be badly wrong. Adaptive joins, an Intelligent Query Processing feature from SQL Server 2017, defer that choice to runtime: the plan contains both options and picks based on the real row count.

## Requirements

- SQL Server 2017 or later, database compatibility level 140 or higher.
- Originally, adaptive joins required batch mode, which in 2017 meant at least one table in the query needed a columnstore index. From SQL Server 2019 (compatibility level 150), batch mode on rowstore extends adaptive joins to plain rowstore tables as well.

## How the Runtime Choice Works

The plan has a single **Adaptive Join** operator with a build input and a probe/outer input. Before execution, SQL Server computes a **threshold row count** from the memory grant for the hash join. At runtime:

- The build side is read first and its rows are counted (and buffered).
- If the actual row count is **at or below the threshold**, the join executes as a **nested loops** join — cheap when the outer side is small, especially with an index seek on the inner table.
- If the count **exceeds the threshold**, it executes as a **hash** join, which scales better for large inputs.

The memory grant is sized for the hash join case, since that is the more memory-hungry option; if nested loops is chosen, some of that grant simply goes unused.

```sql
-- Analytic join where the filtered side might be tiny or huge
SELECT c.CustomerName, SUM(o.Amount) AS Total
FROM dbo.Customers AS c
JOIN dbo.Orders AS o ON o.CustomerId = c.CustomerId
WHERE c.Region = @Region        -- selectivity varies wildly by region
GROUP BY c.CustomerName;
```

With a rare region, nested loops with seeks wins; with a huge region, hash wins. An adaptive join gets both behaviours from one cached plan, which also makes it a defence against parameter-sensitive plan problems for this join choice.

The optimiser only considers an adaptive join when the two candidate join types are both plausible — typically when the estimated outer row count is near the threshold where the cheaper choice flips, and when an index exists that makes the nested loops option viable. If estimates are unambiguous, it simply picks the obvious join type and no adaptive operator appears.

## Reading It in the Plan

In an estimated plan you see the Adaptive Join operator with properties such as the threshold row count and the estimated join type. In an actual plan, the operator reports which join type was actually used at runtime, so you can confirm whether the threshold logic picked hash or nested loops for a given execution. If you never see an Adaptive Join operator, check the compatibility level and whether the query qualifies for batch mode at all.

Because the decision is made per execution, the same cached plan can legitimately run as nested loops for one parameter value and as hash for another — when comparing executions in Query Store, check the actual join type before concluding the plan changed.

## Turning It Off

The feature can be disabled per database if it ever causes trouble:

```sql
ALTER DATABASE SCOPED CONFIGURATION
SET DISABLE_BATCH_MODE_ADAPTIVE_JOINS = ON;
```

## Pitfalls

- Adaptive joins only help the hash-vs-nested-loops decision; they do not fix bad estimates elsewhere in the plan (memory grants, other joins, aggregate choices).
- The build input is fully buffered before the choice is made, so the operator is not suitable for every join shape and the optimiser only considers it where that buffering is acceptable.
- Because the grant is sized for hash, a nested-loops execution may hold more memory than it needs, which matters under heavy concurrency.
- On SQL Server 2017/2019-era rowstore-only databases below compatibility level 150, the feature silently never appears — the columnstore/batch-mode requirement is the usual reason.

## Key Takeaways

- Adaptive joins (SQL Server 2017+, compatibility level 140) defer the hash vs nested loops choice to runtime using a threshold row count.
- At or below the threshold the join runs as nested loops; above it, as hash.
- Originally they needed a columnstore index for batch mode; batch mode on rowstore (2019, level 150) removes that requirement.
- The actual plan shows which join type ran, making the behaviour easy to verify.
