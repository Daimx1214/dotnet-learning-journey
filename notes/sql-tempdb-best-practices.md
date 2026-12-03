# TempDB Best Practices in SQL Server

## What TempDB Is For

TempDB is the shared workspace of a SQL Server instance. Every database on the instance uses the same TempDB, and it is recreated from scratch on every restart, so nothing in it is durable. It holds temporary tables (`#temp` and `##temp`), table variables, work tables for sorts and hash joins that spill from memory, the version store used by snapshot isolation and online index rebuilds, and internal objects such as spool operators. Because every query can touch it, a badly configured TempDB slows down the whole instance, not just one database.

## Sizing TempDB Correctly

TempDB is often left at its tiny default size, which forces constant autogrowth during busy periods. Size it deliberately instead: pre-size the data files to a realistic working size so the files do not grow during normal operation, and set autogrowth to a fixed size in megabytes rather than a percentage (percentage growth on a large file allocates a huge chunk at once and stalls the workload).

```sql
-- Inspect the current TempDB files and their sizes.
SELECT name, physical_name, size * 8 / 1024 AS size_mb,
       max_size, growth, is_percent_growth
FROM tempdb.sys.database_files;

-- Example: pre-size a data file and set fixed autogrowth.
ALTER DATABASE tempdb
MODIFY FILE (NAME = N'tempdev', SIZE = 4096MB, FILEGROWTH = 512MB);
```

A useful starting point is to size TempDB at roughly 20–25% of the size of your largest user database, then monitor and adjust. If autogrowth events still appear regularly in the default trace or Extended Events, the pre-sized value is too small. Keep TempDB on fast storage, separate from user data and log files when possible.

## Multiple Data Files

TempDB contention shows up as waits on allocation pages: `PAGELATCH_UP` on `2:1:1` (SGAM), `2:1:2` (GAM), and `2:1:3` (PFS). These are allocation bitmap pages, and with a single data file every session creating temp objects queues on the same pages. The standard fix is to add data files so allocations spread across files.

The rule of thumb is **one data file per logical CPU, up to 8 files**. Start with 8 if the server has 8 or more CPUs; only add more if allocation contention is still visible after that. All data files should be the same size so SQL Server fills them proportionally (proportional fill), otherwise the largest file takes most of the allocations and the extra files do not help.

```sql
-- Add files so TempDB has one per CPU, up to 8, all the same size.
ALTER DATABASE tempdb
ADD FILE (NAME = N'tempdev2', FILENAME = N'D:\SQLData\tempdb2.ndf',
          SIZE = 4096MB, FILEGROWTH = 512MB);
ALTER DATABASE tempdb
ADD FILE (NAME = N'tempdev3', FILENAME = N'D:\SQLData\tempdb3.ndf',
          SIZE = 4096MB, FILEGROWTH = 512MB);
-- Repeat up to tempdev8. A restart is not required; new files take
-- effect immediately, though existing files keep their contents.
```

Since SQL Server 2016, setup enables trace flag 1118 behaviour by default (uniform extent allocations), so the old advice to enable TF 1118 manually no longer applies.

## Temp Tables vs Table Variables

Both live in TempDB, but they behave differently, and choosing the wrong one is a common performance bug.

| Feature | `#temp` table | Table variable (`@t`) |
|---------|---------------|----------------------|
| Statistics | Yes, created and maintained | No (always estimates 1 row, or 100 rows from SQL Server 2019 with deferred compilation in some cases) |
| Indexes | Yes, including nonclustered after creation | Only via inline index syntax (2014+) |
| Transaction behaviour | Participates, rolled back | Not rolled back |
| Scope | Session (or nested scope) | Batch |
| Recompiles | Can trigger recompiles on DDL | Fewer recompiles |

The practical rule: use a table variable only for genuinely small sets (tens to a few hundred rows) where the plan does not depend on the row count. Use a `#temp` table for larger sets, for anything that needs an index, or when the optimiser needs accurate statistics. If a query with a table variable is slow, switching to a `#temp` table is one of the first things to try.

## The Version Store

When snapshot isolation (`READ_COMMITTED_SNAPSHOT` or `ALLOW_SNAPSHOT_ISOLATION`) is on, every row version is kept in TempDB's version store until no active transaction needs it. A long-running transaction therefore pins old versions and grows TempDB, even if no temp tables exist. The same store is used by online index rebuilds and by triggers on versioned tables. If TempDB grows steadily under a workload with no temp-table usage, look for a long-running transaction holding the version store open.

```sql
-- Find the oldest active transaction and what is using the version store.
SELECT transaction_id, elapsed_time_seconds
FROM sys.dm_tran_active_snapshot_database_transactions
ORDER BY elapsed_time_seconds DESC;

-- TempDB space use by object type.
SELECT SUM(unallocated_extent_page_count) AS free_pages,
       SUM(version_store_reserved_page_count) AS version_store_pages,
       SUM(user_object_reserved_page_count) AS user_object_pages,
       SUM(internal_object_reserved_page_count) AS internal_object_pages
FROM sys.dm_db_file_space_usage;
```

## Monitoring TempDB

Watch three things: free space, autogrowth events, and allocation latch waits. `sys.dm_db_file_space_usage` shows the split between user objects, internal objects, and the version store at a glance. `sys.dm_os_wait_stats` filtered on `PAGELATCH_*` waits, combined with the resource descriptions, reveals allocation contention. Set up an alert on TempDB autogrowth events: in a healthy system they should be rare, because the files are pre-sized.

## Key Takeaways

- TempDB is shared by every database on the instance and is recreated on restart; a bad configuration slows everything down.
- Pre-size data files to a realistic working size and use fixed-megabyte autogrowth, never percentage growth on large files.
- Use one data file per logical CPU, up to 8, all the same size, to spread allocation work and reduce `PAGELATCH` contention on GAM/SGAM/PFS pages.
- Use table variables only for small sets; use `#temp` tables when the optimiser needs statistics, indexes, or a large row count.
- A long-running transaction pins row versions in the version store and can grow TempDB even with no temp tables in use, so monitor it with `sys.dm_db_file_space_usage`.
