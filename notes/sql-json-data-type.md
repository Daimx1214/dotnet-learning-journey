# SQL Server Native JSON Data Type

For years JSON in SQL Server was just `nvarchar(max)` plus functions
like `JSON_VALUE` and `OPENJSON`. SQL Server 2025 adds a native `json`
data type that stores documents in an optimised binary format, plus a
JSON index, while keeping the same query functions.

## Declaring and inserting

```sql
CREATE TABLE Events
(
    Id      int IDENTITY PRIMARY KEY,
    Payload json NOT NULL
);

INSERT INTO Events (Payload)
VALUES ('{"user":"daim","action":"login","attempts":1}');
```

Invalid JSON is rejected on insert, so the column is guaranteed
well-formed, unlike a plain text column where every reader must
defend itself. Reading the column back returns JSON text.

## Querying

The familiar functions work unchanged, and dot notation is not
required:

```sql
SELECT Id,
       JSON_VALUE(Payload, '$.user')   AS [User],
       JSON_VALUE(Payload, '$.action') AS Action
FROM Events
WHERE JSON_VALUE(Payload, '$.action') = 'login';

SELECT *
FROM Events
CROSS APPLY OPENJSON(Payload)
WITH (user nvarchar(50) '$.user', attempts int '$.attempts');
```

`JSON_VALUE` extracts a scalar, `JSON_QUERY` extracts an object or
array, `JSON_PATH_EXISTS` tests for a path, and `OPENJSON` shreds a
document into rows and columns.

## Indexing

A JSON index (`CREATE JSON INDEX ... ON Events(Payload)`) indexes
paths inside the documents so predicates on `JSON_VALUE` paths can
seek instead of scanning and parsing every document. The older
alternative still works: a computed column extracting a hot path,
with a normal index on it.

```sql
ALTER TABLE Events
ADD Action AS JSON_VALUE(Payload, '$.action');
CREATE INDEX IX_Events_Action ON Events(Action);
```

## Pitfalls and complexity

- Native `json` needs SQL Server 2025 (or Azure SQL); older versions
  must stay with `nvarchar(max)` and a `CHECK (ISJSON(col) = 1)`.
- JSON is for genuinely schemaless payloads. Columns you filter, join,
  and constrain on every query still belong in real typed columns.
- `JSON_VALUE` returns text; cast explicitly for numeric comparison
  or `'10' < '2'` string ordering will bite.
- Deeply nested documents and huge arrays parse slowly; keep payloads
  modest and shred with `OPENJSON` only where needed.

## Key Takeaways

- The `json` type validates on write and stores documents in binary
  form; the query functions are the familiar ones.
- `JSON_VALUE` for scalars, `JSON_QUERY` for objects, `OPENJSON` to
  shred into rows.
- Index hot paths with a JSON index or an indexed computed column.
- Relational columns first; JSON for the truly variable part.
