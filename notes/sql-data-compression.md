# SQL Server Data Compression (SQL)

Data compression shrinks tables and indexes on disk, which usually means fewer pages read from storage and more data fitting in memory. The trade is CPU: every page must be compressed on write and decompressed on read. Whether that trade pays off depends on the workload — read-heavy analytics tables almost always win, write-heavy transactional tables often do not.

## The Three Compression Types

```sql
-- ROW: squeezes each row (variable-length storage, no repeated values).
-- PAGE: everything ROW does, plus prefix and dictionary compression per page.
-- COLUMNSTORE: stores columns together, compresses each column separately.
ALTER TABLE Orders REBUILD WITH (DATA_COMPRESSION = PAGE);
ALTER INDEX IX_Orders_CustomerId ON Orders REBUILD WITH (DATA_COMPRESSION = ROW);
```

ROW compression is conservative: it stores fixed-length columns in variable-length format and drops trailing blanks, saving space with almost no CPU cost. PAGE adds prefix compression (repeated values at the start of a column are stored once per page) and dictionary compression (repeated values anywhere on the page are stored once), which is where the big savings come from. COLUMNSTORE is a different storage engine altogether — data is stored column by column and heavily compressed — and it is meant for analytics, not for tables you update row by row.

`COLUMNSTORE_ARCHIVE` squeezes a columnstore index further for cold data you rarely read. And a table can mix types: the heap/clustered index at PAGE, one nonclustered index at ROW, another left uncompressed.

## Estimating the Savings First

Never compress blindly. `sp_estimate_data_compression_savings` samples the table and reports the expected size before and after, without changing anything:

```sql
EXEC sp_estimate_data_compression_savings
    @schema_name = 'dbo',
    @object_name = 'Orders',
    @index_id = NULL,          -- NULL = all indexes on the table
    @partition_number = NULL,
    @data_compression = 'PAGE';
```

The output shows `size_with_current_compression_setting_KB` next to `size_with_requested_compression_setting_KB`. If the saving is under roughly 20%, the CPU cost usually is not worth it — leave the table alone. For a live check of how fragmented and full your pages actually are, use `sys.dm_db_index_physical_stats` and look at `avg_page_space_used_in_percent`.

## Applying Compression

Compression is applied by rebuilding the index, which for a large table is a heavy operation — schedule it in a maintenance window, and use `ONLINE = ON` on Enterprise edition to keep the table available:

```sql
-- Compress the whole table (clustered index + heap) at PAGE level.
ALTER TABLE Orders REBUILD WITH (DATA_COMPRESSION = PAGE, ONLINE = ON);

-- Compress a single partition (partitioned tables can differ per partition).
ALTER TABLE Orders REBUILD PARTITION = 3 WITH (DATA_COMPRESSION = PAGE);
```

New rows inherit the table's compression setting automatically. If you bulk-load into a compressed heap, SQL Server can compress the incoming rows directly; small trickle inserts into a PAGE-compressed table may initially land uncompressed and get compressed later by a background process, so do not panic if the size does not drop instantly.

## When to Compress — and When Not To

Compress when the table is large, read-heavy, and has repeating values: order history, audit logs, archived data, reporting tables. PAGE compression on a wide table with many repeated values commonly saves 40–60%.

Do not compress when the table is small (under a few MB, the metadata overhead eats the gain), when it is updated constantly (every update pays compression CPU, and PAGE compression can slow high-frequency OLTP), or when the data is already compressed or random — encrypted columns, images, and GUID-heavy keys barely shrink. And never compress a table just because you can: measure first, compress second, re-measure after.

## Key takeaways

- ROW saves a little with almost no CPU; PAGE adds prefix and dictionary compression and is the usual choice; COLUMNSTORE is for analytics workloads.
- Run `sp_estimate_data_compression_savings` first and only compress when the saving is meaningful (roughly 20%+).
- Apply compression with `ALTER TABLE ... REBUILD` or `ALTER INDEX ... REBUILD`, online on Enterprise edition.
- Compression trades CPU for I/O and memory — a win for read-heavy tables, often a loss for write-heavy OLTP.
- Skip small tables, heavily updated tables, and already-compressed or random data.
