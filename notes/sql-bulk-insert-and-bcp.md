# BULK INSERT, bcp, and SqlBulkCopy

## The Problem With Row-by-Row Inserts

Inserting 100,000 rows one statement at a time means 100,000 round trips, 100,000 transaction-log records, and 100,000 query compilations. Bulk loading replaces that with a single streaming operation: the engine reads the source, applies minimal logging where possible, and writes pages in bulk. The difference is orders of magnitude — minutes become seconds — and it is the single biggest easy win in data loading.

## BULK INSERT Statement

`BULK INSERT` loads a file directly into a table from T-SQL. It is the simplest option when the file is already on a path the SQL Server service account can read:

```sql
BULK INSERT dbo.Customers
FROM 'D:\Data\customers.csv'
WITH (
    FORMAT = 'CSV',
    FIRSTROW = 2,              -- skip the header row
    FIELDTERMINATOR = ',',
    ROWTERMINATOR = '\n',
    BATCHSIZE = 10000,         -- commit in batches of 10,000 rows
    TABLOCK,                   -- table lock: enables minimal logging on a heap/empty table
    ERRORFILE = 'D:\Data\customers_errors.txt'
);
```

`BATCHSIZE` bounds how much work is lost if the load fails partway, and `TABLOCK` is what lets SQL Server take a bulk-update lock and skip per-row logging when the table is empty or a heap. `ERRORFILE` captures rows that failed to parse so the rest of the load still succeeds.

## The bcp Utility

`bcp` is the command-line sibling of `BULK INSERT`, useful in scripts and ETL pipelines where you are not already inside T-SQL:

```bash
bcp dbo.Customers in D:\Data\customers.csv \
    -S localhost -d ShopDb -T \
    -c -t "," -r "\n" \
    -b 10000 \
    -e D:\Data\customers_errors.txt
```

`-T` uses a trusted (Windows) connection, `-c` means character data, `-t` and `-r` set the field and row terminators, `-b` is the batch size, and `-e` is the error file. `bcp` can also export (`out`) and format files (`format nul -f` generates a format file for fixed-width or tricky layouts).

## SqlBulkCopy in .NET

When the data is already in memory — a `DataTable`, a `DbDataReader`, or an `IDataReader` — `SqlBulkCopy` streams it to SQL Server without writing an intermediate file:

```csharp
using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();

using var bulk = new SqlBulkCopy(connection)
{
    DestinationTableName = "dbo.Customers",
    BatchSize = 10_000,
    BulkCopyTimeout = 600
};
bulk.ColumnMappings.Add("CustomerId", "CustomerId");
bulk.ColumnMappings.Add("FullName", "Name");

await bulk.WriteToServerAsync(dataTable);
```

`WriteToServerAsync` accepts a `DataTable` or any `IDataReader`. Column mappings are required when source and destination names differ; without them, columns are matched by position, which is a silent-mismatch trap.

## Batch Size and Locking

Batch size is a trade-off. Small batches (1,000–10,000 rows) keep transactions short, limit log growth, and let a failure discard only the current batch. Very large batches reduce per-batch overhead but hold locks longer and make a single failure expensive. A practical starting point is 10,000 rows. `TABLOCK` (via `SqlBulkCopyOptions.TableLock`) allows minimal logging when the table is empty or a heap and no indexes force row-by-row work; without it, every row is fully logged and bulk loading is only modestly faster than individual inserts.

## Error Handling

Bulk loads fail in two ways: the whole operation fails (bad connection, wrong table), or individual rows fail (a string too long for the column, a bad date). Use an error file (`ERRORFILE` / `-e`) to capture bad rows instead of aborting the load, and validate before loading when correctness matters more than speed: load into a staging table with wide `NVARCHAR` columns, then `INSERT ... SELECT` with explicit casts and `TRY_CAST` into the final table. That two-step pattern turns parse errors into queryable rows instead of a failed job.

## Performance Comparison

Row-by-row inserts pay a round trip, a log record, and a lock per row, so throughput is typically measured in hundreds to a few thousand rows per second. A bulk load streams rows in batches with minimal logging, so throughput is typically measured in tens of thousands to hundreds of thousands of rows per second — roughly one to two orders of magnitude faster. The exact factor depends on row width, indexes, triggers, and recovery model (minimal logging needs the simple or bulk-logged recovery model), so measure on your own table rather than trusting a quoted number.

## Key Takeaways

- Row-by-row inserts pay per-row round trips and logging; bulk loading streams rows and can be one to two orders of magnitude faster.
- `BULK INSERT` loads a file from T-SQL; `bcp` is its command-line equivalent for scripts.
- `SqlBulkCopy` streams in-memory data (a `DataTable` or `IDataReader`) with no intermediate file.
- Use a batch size around 10,000 rows and `TABLOCK` for minimal logging on empty tables or heaps.
- Capture bad rows with an error file, or load into a staging table and validate with `TRY_CAST` before the final insert.
