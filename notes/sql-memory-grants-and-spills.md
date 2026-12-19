# Memory Grants and Spills in SQL Server

Sorts and hash joins need working memory. Before a query runs, SQL
Server reserves a memory grant for it based on the estimated row
counts. When the estimate is wrong, the query either waits for
memory it does not need, or runs short and spills intermediate data
to `tempdb` — one of the most common hidden causes of a query
suddenly getting slow.

## How Grants Work

During optimisation, SQL Server estimates how many rows each sort
or hash operator will process and how wide they are, then requests
a grant sized to hold that work in memory. The grant is reserved
before execution starts and held for the query's duration, even if
the operator that needed it runs briefly. Grants come from a
limited pool, so oversized grants block other queries and undersized
grants cause spills.

Parallel queries multiply the effect: each thread needs its own
share, so a high `MAXDOP` inflates the total grant for the same
logical work.

## Spills: Sort and Hash

- **Sort spill** — the sort does not fit in its grant, so partially
  sorted runs are written to `tempdb` and merged back. You see a
  warning on the Sort operator in the execution plan.
- **Hash spill** — a hash join or aggregate builds a hash table
  bigger than its grant; partitions are spilled to `tempdb` and
  processed in multiple passes (grace hash). Extreme cases recurse
  further.

Spills turn memory-speed work into disk I/O against `tempdb`, often
making a query many times slower, and heavy spilling from many
queries can saturate `tempdb` for everyone.

## Seeing Grants and Waits

```sql
SELECT session_id,
       requested_memory_kb,
       granted_memory_kb,
       used_memory_kb,
       ideal_memory_kb,
       wait_time_ms,
       grant_time
FROM sys.dm_exec_query_memory_grants
ORDER BY granted_memory_kb DESC;
```

Rows with a `NULL` `grant_time` and growing `wait_time_ms` are
queued waiting for memory; those waits surface as
`RESOURCE_SEMAPHORE` in `sys.dm_os_wait_stats` and per-session wait
info. Comparing `used_memory_kb` with `granted_memory_kb` shows
wasted reservations, and `ideal_memory_kb` shows what the query
actually wanted.

## Fixes

1. **Fix the estimate, not the grant.** Stale statistics and
   parameter sniffing are the usual root causes. Update statistics,
   and check the plan for estimated vs actual rows at the spilling
   operator.
2. **Remove the sort/hash entirely.** An index that provides the
   required order eliminates the sort; an index supporting a merge
   or nested-loops join avoids the hash build.
3. **Reduce row width.** Selecting only needed columns shrinks the
   memory each row needs in the sort or hash table.
4. **Tune parallelism.** A sensible `MAXDOP` (and cost threshold)
   stops small queries taking parallel grants they cannot use well.
5. **Memory grant feedback.** Newer SQL Server versions adjust the
   grant for a cached plan based on previous executions, shrinking
   grants that were wasted and growing ones that spilled — helpful,
   but it cannot rescue a fundamentally bad estimate.

## Key Takeaways

- Sorts and hashes run on a pre-reserved memory grant sized from
  cardinality estimates; wrong estimates cause waits or spills.
- Spills write intermediate data to `tempdb`, making queries far
  slower and pressuring every other workload using `tempdb`.
- `sys.dm_exec_query_memory_grants` shows requested, granted, used,
  and ideal memory; queued grants appear as `RESOURCE_SEMAPHORE`
  waits.
- Fix statistics and estimates first, add indexes to remove sorts
  and hashes, trim column width, and keep `MAXDOP` sane.
