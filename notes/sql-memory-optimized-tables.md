# SQL Server Memory-Optimized Tables (In-Memory OLTP)

Memory-optimized tables keep their data entirely in RAM and use lock-free,
multi-version concurrency instead of page latches and locks. They shine for
high-throughput OLTP hot spots: session state, shopping carts, order intake —
workloads where thousands of small transactions per second collide on the
same pages. The trade-off is memory: the whole table plus its indexes must
fit in RAM.

## Creating One

A memory-optimized table needs a memory-optimized filegroup first, then the
table is declared with `MEMORY_OPTIMIZED = ON`:

```sql
CREATE TABLE dbo.ShoppingCart
(
    CartId     INT          NOT NULL PRIMARY KEY NONCLUSTERED
                            HASH WITH (BUCKET_COUNT = 131072),
    CustomerId INT          NOT NULL,
    Total      DECIMAL(10,2) NOT NULL
)
WITH (MEMORY_OPTIMIZED = ON, DURABILITY = SCHEMA_AND_DATA);
```

Every memory-optimized table must have at least one index, and primary keys
are always nonclustered — there is no clustered B-tree because rows are not
stored on pages at all.

## Durability Options

- `SCHEMA_AND_DATA` (default): changes are written to the transaction log and
  checkpoint files, so data survives a restart like a normal table.
- `SCHEMA_ONLY`: only the definition is durable; data is lost on restart.
  Perfect for caches and staging tables, where durability is wasted I/O.

```sql
CREATE TABLE dbo.SessionCache
(
    SessionId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY NONCLUSTERED
              HASH WITH (BUCKET_COUNT = 65536),
    Payload   NVARCHAR(4000)   NOT NULL
)
WITH (MEMORY_OPTIMIZED = ON, DURABILITY = SCHEMA_ONLY);
```

## Hash vs Range Indexes

Hash indexes answer equality lookups (`WHERE CartId = @id`) in near-constant
time but cannot do range scans or ordering. Range indexes are Bw-trees that
support `<`, `>`, `ORDER BY`, and inequality predicates, at slightly higher
cost. A table can mix both: hash on the primary key, range on a date column.

Bucket count matters for hash indexes. Aim for roughly 1–2 times the number
of distinct key values. For 100,000 expected carts, `BUCKET_COUNT = 131072`
(the next power of two above 100,000) keeps chains short; far too few buckets
means long chains and slow lookups, far too many wastes memory.

## Natively Compiled Stored Procedures

Procedures marked `NATIVE_COMPILATION` are compiled to machine code at
creation time and can only touch memory-optimized tables:

```sql
CREATE PROCEDURE dbo.AddToCart
    @CartId INT, @CustomerId INT, @Total DECIMAL(10,2)
WITH NATIVE_COMPILATION, SCHEMABINDING, EXECUTE AS OWNER
AS
BEGIN ATOMIC WITH
(
    TRANSACTION ISOLATION LEVEL = SNAPSHOT,
    LANGUAGE = N'us_english'
)
    INSERT INTO dbo.ShoppingCart (CartId, CustomerId, Total)
    VALUES (@CartId, @CustomerId, @Total);
END;
```

The `BEGIN ATOMIC` block is mandatory: the whole procedure is one transaction
with snapshot isolation, so readers never block writers.

## Worked Example: Sizing

A cart row of about 100 bytes with 1,000,000 carts needs roughly
100,000,000 bytes ≈ 95 MB for data, plus index overhead of a similar order.
Budget at least twice the raw data size in RAM, and monitor with
`sys.dm_db_xtp_table_memory_stats` before blaming the application.

## Common Pitfalls

- Using memory-optimized tables for large reporting tables that do not fit
  comfortably in RAM; disk-based tables with a good buffer pool win there.
- Choosing a tiny `BUCKET_COUNT`, then wondering why point lookups crawl.
- Expecting foreign keys to disk-based tables or all T-SQL features; several
  are unsupported (for example, no `IDENTITY` gaps guarantees, limited types
  such as no `NVARCHAR(MAX)` in older versions).
- Forgetting `SCHEMA_ONLY` data disappears on restart — by design.
- Ignoring memory pressure: when RAM runs out, inserts fail with error 41805.

## Key Takeaways

- Memory-optimized tables trade RAM for lock-free, latch-free throughput.
- `SCHEMA_AND_DATA` is durable; `SCHEMA_ONLY` is a fast, volatile cache.
- Hash indexes serve equality only; range indexes serve scans and ordering.
- Size hash buckets near the distinct-key count (next power of two is a
  good default).
- Natively compiled procedures must be atomic and snapshot-isolated.
