# SQL Index Fragmentation

An index is only fast when its pages are physically ordered the
way the B-tree expects. Fragmentation measures how far the
physical storage has drifted from that ideal, and it grows as
rows are inserted, updated, and deleted in random key order.

## Internal vs External Fragmentation

**External fragmentation** is logical disorder: the pages of an
index are out of order on disk, so a range scan jumps around
instead of reading sequentially. It is measured by
`avg_fragmentation_in_percent` — the fraction of pages that are
out of logical order.

**Internal fragmentation** is wasted space inside pages: a page
that is only 60% full because rows were deleted or because page
splits moved half the rows elsewhere. It is measured by
`avg_page_space_used_in_percent`. A half-empty page means the
index is bigger than it needs to be, so more pages must be read
for the same rows.

Both are caused by the same thing — page splits. When a page is
full and a new row belongs in the middle of it, SQL Server splits
the page in two, moving half the rows. Random inserts (GUID keys,
random `IDENTITY` gaps filled later) split constantly; sequential
inserts (ever-increasing keys) almost never do.

## Measuring It

`sys.dm_db_index_physical_stats` reports fragmentation per index:

```sql
SELECT
    OBJECT_NAME(ips.object_id) AS TableName,
    i.name AS IndexName,
    ips.avg_fragmentation_in_percent,
    ips.avg_page_space_used_in_percent,
    ips.page_count,
    ips.fragment_count
FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
JOIN sys.indexes i
  ON i.object_id = ips.object_id AND i.index_id = ips.index_id
WHERE ips.page_count > 1000            -- small indexes are not worth fixing
  AND ips.avg_fragmentation_in_percent > 5
ORDER BY ips.avg_fragmentation_in_percent DESC;
```

The `LIMITED` mode is fast enough for routine checks; `DETAILED`
walks every page and is only needed for precise space analysis.
`page_count > 1000` filters out tiny indexes where fragmentation
is noise.

## Worked Example

A `Sales.Orders` table with a nonclustered index on
`OrderDate` after a month of random-key inserts reports:

```
TableName     IndexName              avg_fragmentation_in_percent  page_count
Sales.Orders  IX_Orders_OrderDate    42.7                          18,430
```

42.7% of the index's 18,430 pages are out of logical order, so a
range scan over a month of orders reads pages in a scattered
pattern instead of sequentially.

## REORGANIZE vs REBUILD

The fix depends on the number:

| Fragmentation | Action |
|---|---|
| Under 5% | Do nothing. |
| 5% – 30% | `ALTER INDEX ... REORGANIZE` |
| Over 30% | `ALTER INDEX ... REBUILD` |

`REORGANIZE` is an online, lightweight defragmentation: it
reorders leaf pages and compacts them in place, using minimal
locks and no extra disk space. It fixes external fragmentation
but does not fully rebuild the B-tree.

```sql
ALTER INDEX IX_Orders_OrderDate ON Sales.Orders REORGANIZE;
```

`REBUILD` drops the index and recreates it from scratch, which
removes both internal and external fragmentation and can also
change the fill factor. It needs roughly 1.2x the index size in
free space (or a `SORT_IN_TEMPDB` plan) and takes an exclusive
lock unless `ONLINE = ON` (Enterprise edition).

```sql
ALTER INDEX IX_Orders_OrderDate ON Sales.Orders
REBUILD WITH (FILLFACTOR = 90, ONLINE = ON);
```

A `FILLFACTOR` of 90 leaves 10% free space in each leaf page, so
future inserts have room and split less often. The default 100
(fill every page) is right for read-mostly indexes and wrong for
indexes on a hot insert key.

## Prevention

Fragmentation is cheaper to prevent than to fix. Use
ever-increasing keys (`IDENTITY`, sequences) instead of random
GUIDs for clustered keys, choose a fill factor below 100 for
indexes on frequently inserted keys, and schedule maintenance
with a job that reorganizes at 5–30% and rebuilds above 30%
instead of rebuilding everything nightly. Rebuilding an index
that is 2% fragmented wastes I/O and log space for no gain.

## Key Takeaways

- External fragmentation is out-of-order pages, measured by
  `avg_fragmentation_in_percent`; internal fragmentation is
  half-empty pages, measured by `avg_page_space_used_in_percent`.
- Page splits from random-key inserts are the root cause;
  sequential keys fragment far less.
- Check with `sys.dm_db_index_physical_stats` in `LIMITED`
  mode, and ignore indexes under about 1,000 pages.
- Reorganize at 5–30% fragmentation, rebuild above 30%;
  reorganize is light and online, rebuild is a full recreation.
- `FILLFACTOR = 90` leaves room for future inserts on hot keys;
  the default 100 suits read-mostly indexes.
- In the worked example, `IX_Orders_OrderDate` at 42.7%
  fragmentation over 18,430 pages needs a rebuild, not a
  reorganize.
