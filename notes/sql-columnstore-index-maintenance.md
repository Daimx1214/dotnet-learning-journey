# SQL Server Columnstore Index Maintenance

A columnstore index stores data column by column in compressed segments instead
of row by row, which makes large analytical scans fast because only the needed
columns are read and compression is high. Maintenance is mostly about keeping
rowgroups large, compressed, and free of deleted rows, rather than the page-split
and fragmentation concerns of rowstore indexes.

## Rowgroups and Delta Stores

Data is organized into rowgroups of up to 1,048,576 rows. A full rowgroup is
compressed into column segments; a rowgroup needs at least about 102,400 rows to
compress well, so small inserts do not go straight into compressed storage.
Instead, new rows land in a delta store, which is an ordinary rowstore heap
attached to the index. Queries read both the compressed rowgroups and any delta
stores, so many open delta stores slow scans down.

```sql
SELECT state_desc, COUNT(*) AS Rowgroups, SUM(total_rows) AS Rows,
       SUM(deleted_rows) AS DeletedRows
FROM sys.dm_db_column_store_row_group_physical_stats
WHERE object_id = OBJECT_ID('dbo.Sales')
GROUP BY state_desc;
```

States you will see include `COMPRESSED` for finished rowgroups and `OPEN` or
`CLOSED` for delta stores that are still accepting rows or waiting to be
compressed.

## The Tuple Mover

A background process called the tuple mover watches delta stores and compresses
a closed delta store into a columnstore rowgroup once it reaches the row
threshold (about 102,400 rows) or is closed by other means. Bulk inserts of
102,400 rows or more per batch can go directly into compressed rowgroups,
bypassing the delta store, which is why large batch loads are preferred for
columnstore tables. Trickle inserts of a few rows at a time create many small
delta stores and poor compression until the tuple mover or a rebuild combines
them.

## Deleted and Updated Rows

Deleting from a compressed rowgroup does not rewrite it immediately; the row is
marked in a deleted bitmap and skipped during scans. Updates are a delete plus
an insert, so the new version lands in a delta store. Over time a rowgroup can
accumulate many deleted rows that still cost scan time. As a rule of thumb, when
deleted rows exceed roughly 10 to 20 percent of a rowgroup, rebuilding it is
worthwhile; check `deleted_rows` in the DMV above instead of guessing.

## Rebuild Versus Reorganize

`ALTER INDEX ... REORGANIZE` is the lighter operation: it forces delta stores
to compress and merges small rowgroups where possible, and in newer versions can
remove deleted rows from compressed rowgroups, all online. `REBUILD` recreates
the whole index, combining rowgroups and dropping deleted rows completely, but
costs more time, log, and CPU. A common pattern is regular reorganize plus a
rebuild when deleted-row percentage or fragmentation stays high.

```sql
-- Light maintenance: compress delta stores, merge small rowgroups
ALTER INDEX IX_Sales_Columnstore ON dbo.Sales REORGANIZE;

-- Heavy maintenance when deleted rows are a large share
ALTER INDEX IX_Sales_Columnstore ON dbo.Sales REBUILD;
```

## Worked Example: Reading the DMV

Suppose the query above returns one `COMPRESSED` group with 1,048,576 total rows
and 262,144 deleted rows, plus an `OPEN` delta store with 5,000 rows. The
deleted share is 262,144 / 1,048,576 = 25%, above the 10-20% guideline, so a
rebuild (or reorganize with deleted-row removal where supported) is justified:
after maintenance, scans read about 786,432 live rows instead of walking past
262,144 dead ones. The 5,000-row delta store is normal for recent inserts and
will be compressed by the tuple mover once it grows or is forced.

## Common Pitfalls

- Loading a columnstore table row by row, creating many tiny delta stores;
  batch inserts of at least about 102,400 rows compress directly.
- Rebuilding on a fixed schedule regardless of deleted rows or rowgroup sizes,
  wasting maintenance windows; measure with the DMV first.
- Expecting columnstore to help small point lookups; it is built for large
  scans and aggregations, and a rowstore index usually serves single-row
  queries better.
- Forgetting that updates create deleted rows plus delta-store inserts, so
  update-heavy tables degrade until maintenance runs.

## Key Takeaways

- Rowgroups hold up to 1,048,576 rows; about 102,400 rows are needed to compress well.
- Small inserts go to delta stores; the tuple mover compresses them in the background.
- Deletes are bitmap marks, and updates are delete plus insert, until maintenance cleans up.
- Reorganize is the light option; rebuild fully combines rowgroups and drops deleted rows.
- Drive maintenance from `sys.dm_db_column_store_row_group_physical_stats`, not a blind schedule.
