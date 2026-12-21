# OPENROWSET: Reading Files and External Data as Tables in SQL Server

`OPENROWSET` is a T-SQL function that returns a rowset from somewhere other
than a normal table: a file on disk, or an OLE DB data source. It is the
quick, ad-hoc way to pull external data into a query without creating
permanent objects. For repeated production access, external tables
(PolyBase) are usually the better tool.

## BULK mode: files as a single column

With `BULK`, OPENROWSET reads a whole file into one column. The three
single-value options decide the type:

- `SINGLE_CLOB` — file as `varchar(max)` (ASCII/ANSI text)
- `SINGLE_NCLOB` — file as `nvarchar(max)` (Unicode text)
- `SINGLE_BLOB` — file as `varbinary(max)` (binary: images, PDFs)

This is perfect for loading a JSON or XML document and shredding it with
`OPENJSON` / XML methods in the same query.

## Worked example: load JSON with SINGLE_CLOB

Suppose `C:\data\orders.json` contains:

```json
[{"OrderId": 1, "Customer": "Ayesha", "Total": 250.50},
 {"OrderId": 2, "Customer": "Bilal",  "Total": 99.99}]
```

Load and shred it in one statement:

```sql
SELECT j.OrderId, j.Customer, j.Total
FROM OPENROWSET(
         BULK 'C:\data\orders.json',
         SINGLE_CLOB
     ) AS f
CROSS APPLY OPENJSON(f.BulkColumn)
    WITH (
        OrderId  int,
        Customer nvarchar(100),
        Total    decimal(10,2)
    ) AS j;
-- Result: 2 rows -> (1, Ayesha, 250.50), (2, Bilal, 99.99)
```

The file path is resolved **on the SQL Server machine**, not on the client,
and the SQL Server service account needs read permission on the folder.
That single fact explains most "it worked on my laptop" OPENROWSET errors.

## Ad-hoc OLE DB mode

Without `BULK`, OPENROWSET connects through an OLE DB provider:

```sql
SELECT *
FROM OPENROWSET('MSOLEDBSQL',
                'Server=otherbox;Trusted_Connection=yes;',
                'SELECT OrderId, Total FROM Sales.Orders');
```

This needs the `Ad Hoc Distributed Queries` server option enabled
(`sp_configure`), which many DBAs keep off for security. A linked server
is the governed alternative when the same remote source is queried often.

## Permissions

- BULK mode requires the `ADMINISTER BULK OPERATIONS` permission (or
  membership in the `bulkadmin` fixed server role). Ordinary table
  permissions are not enough, because reading arbitrary server files is
  powerful.
- The service account (or the impersonated login context) must be able to
  read the file path itself.

## OPENROWSET vs PolyBase external tables

| Aspect | OPENROWSET (BULK) | External table (PolyBase) |
| --- | --- | --- |
| Setup | None, ad-hoc | External data source + table DDL |
| Formats | Whole file as one value | CSV, Parquet, Delta with schema |
| Best for | One-off JSON/XML/binary loads | Repeated queries over a data lake |
| Pushdown | None | Predicate/projection pushdown possible |

Azure SQL / Fabric also support `OPENROWSET` directly over Parquet/CSV in
blob storage with a `FORMAT` clause, which blurs the line, but on-premises
the table above is the practical split.

## Common pitfalls

- Forgetting the path is server-side, then debugging a client-side path.
- Using `SINGLE_CLOB` for a UTF-16 file; use `SINGLE_NCLOB` instead or the
  text comes back garbled.
- Granting bulk permission broadly; it is effectively file-read access on
  the server, so scope it to the logins that need it.

## Key Takeaways

- `OPENROWSET(BULK ..., SINGLE_CLOB/NCLOB/BLOB)` loads a whole file as one
  value, ideal with `OPENJSON` for JSON documents.
- Paths are resolved on the server, under the service account.
- BULK mode needs `ADMINISTER BULK OPERATIONS` / `bulkadmin`.
- Ad-hoc OLE DB mode needs `Ad Hoc Distributed Queries` enabled; prefer
  linked servers or PolyBase external tables for repeated access.
