# SQL Server OPENJSON

`OPENJSON` shreds a JSON document into rows and columns, so JSON stored in
an `nvarchar(max)` column (or received as a parameter) can be joined,
filtered, and aggregated with ordinary SQL.

## Default Schema

Without a `WITH` clause, `OPENJSON` returns one row per element/property
with columns `key`, `value`, and `type`:

```sql
SELECT [key], [value], [type]
FROM OPENJSON('{"name":"Ali","age":20,"tags":["cs","sql"]}');
```

```text
key   value          type
----- -------------- ----
name  Ali            1
age   20             2
tags  ["cs","sql"]   4
```

`type` codes: 0 = null, 1 = string, 2 = number, 3 = boolean,
4 = array, 5 = object. For arrays, `key` is the zero-based index.

## Explicit Schema with WITH

The `WITH` clause maps JSON paths to typed columns — the form you want for
real queries:

```sql
DECLARE @json nvarchar(max) = N'[
  {"Id":1,"Name":"Ali","Tags":["cs","sql"]},
  {"Id":2,"Name":"Sara","Tags":["dotnet"]}
]';

SELECT Id, Name, Tags
FROM OPENJSON(@json)
WITH (
    Id   int            '$.Id',
    Name nvarchar(50)   '$.Name',
    Tags nvarchar(max)  '$.Tags' AS JSON
);
```

```text
Id  Name  Tags
--  ----  --------------
1   Ali   ["cs","sql"]
2   Sara  ["dotnet"]
```

`AS JSON` keeps the value as a JSON fragment; without it, an object/array
value in a scalar column comes back as `NULL` in lax mode. Shred the tags
further with `CROSS APPLY OPENJSON(Tags)` to get one row per tag.

## Nested Paths

Paths navigate nested objects directly: `'$.Address.City'`, array elements
with `'$.Items[0].Sku'`. A path can also be rooted at a sub-document by
passing a second argument: `OPENJSON(@json, '$.Orders')`.

## Strict vs Lax Path Mode

By default paths are lax: a missing property yields `NULL`. Prefixing a
path with `strict` makes a missing property (or wrong type) raise an error:

```sql
WITH (Id int 'strict $.Id', Name nvarchar(50) '$.Name')
```

Use strict for fields that must exist, so malformed input fails loudly
instead of inserting silent NULLs.

## Pitfalls

- `OPENJSON` on invalid JSON raises an error; guard with `ISJSON(@json) = 1`.
- Numbers come back as text in the default schema — cast or use `WITH`.
- JSON property names are case-sensitive in paths: `$.Id` does not match
  `"id"`.
- Shredding big JSON per row in a hot query is CPU-heavy; consider computed
  columns with `JSON_VALUE` plus an index for frequently filtered fields.

## Key Takeaways

- Default schema gives `key`/`value`/`type` rows; `type` 4 = array, 5 = object.
- `WITH (...)` maps paths to typed columns; use `AS JSON` for fragments.
- `CROSS APPLY OPENJSON` shreds nested arrays into rows.
- `strict` paths error on missing properties; lax paths return NULL.
- Validate with `ISJSON` when input is untrusted.
