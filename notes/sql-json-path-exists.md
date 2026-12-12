# JSON_PATH_EXISTS in SQL Server 2022

`JSON_PATH_EXISTS` tests whether a path is present in a JSON
document, returning `1`, `0`, or `NULL`. Added in SQL Server 2022
(and Azure SQL), it fixes an old ambiguity: before it, there was no
clean way to tell "property missing" from "property is JSON `null`".

## The Ambiguity It Fixes

`JSON_VALUE` in its default lax mode returns SQL `NULL` for a
missing property, for a property whose value is JSON `null`, and
for a property that holds an object or array (because it only
extracts scalars). All three look identical:

```sql
DECLARE @doc nvarchar(max) =
    N'{"name":"Daim","skills":["C#","SQL"],"address":null}';

SELECT JSON_VALUE(@doc, '$.address') AS Address,  -- NULL (JSON null)
       JSON_VALUE(@doc, '$.phone')   AS Phone,    -- NULL (missing)
       JSON_VALUE(@doc, '$.skills')  AS Skills;   -- NULL (array)
```

## Basic Use

```sql
SELECT JSON_PATH_EXISTS(@doc, '$.address')    AS HasAddress,  -- 1
       JSON_PATH_EXISTS(@doc, '$.phone')      AS HasPhone,    -- 0
       JSON_PATH_EXISTS(@doc, '$.skills[1]')  AS HasSecond,   -- 1
       JSON_PATH_EXISTS(@doc, '$.skills[5]')  AS HasSixth,    -- 0
       JSON_PATH_EXISTS(NULL, '$.name')       AS NullDoc;     -- NULL
```

The path exists if the property or array element is present,
whatever its value — including JSON `null`. The result is `NULL`
only when the input document itself is SQL `NULL`, which is a
fourth, separate state worth handling explicitly in filters:

```sql
-- Rows where the property exists but is JSON null (or non-scalar):
SELECT *
FROM dbo.ApiMessages
WHERE JSON_PATH_EXISTS(message_json, '$.customer.email') = 1
  AND JSON_VALUE(message_json, '$.customer.email') IS NULL;

-- Rows where the property is genuinely absent:
SELECT *
FROM dbo.ApiMessages
WHERE JSON_PATH_EXISTS(message_json, '$.customer.email') = 0;
```

It also works in a `CHECK` constraint to require a property:

```sql
ALTER TABLE dbo.Orders
ADD CONSTRAINT ck_orders_customer_id
CHECK (JSON_PATH_EXISTS(payload, '$.customer.id') = 1);
```

## Lax and Strict Path Modes

JSON paths accept a mode prefix. `lax` is the default: a missing
path quietly produces `NULL` from `JSON_VALUE`. `strict` makes
`JSON_VALUE` raise an error instead, which is useful for catching
unexpected payload shapes:

```sql
SELECT JSON_VALUE(@doc, 'lax $.phone');     -- NULL
SELECT JSON_VALUE(@doc, 'strict $.phone');  -- error 13608
```

`JSON_PATH_EXISTS` is the gentler tool for the same question: it
reports absence as `0` rather than raising, so existence checks in
`WHERE` clauses and constraints do not need error handling. Use
strict mode when a missing path means the data is broken and the
query should fail loudly; use `JSON_PATH_EXISTS` when absence is a
normal case to filter or classify.

## Pitfalls and When to Use

- Property names in paths are case-sensitive: `$.Name` does not
  match `"name"`, and the function returns `0`.
- A SQL `NULL` document yields `NULL`, not `0`, so
  `JSON_PATH_EXISTS(...) = 0` silently excludes those rows; add an
  explicit `IS NULL` branch if they should count as "missing".
- Existence is not validity: pair it with `ISJSON` when the input
  might not be well-formed JSON at all.
- On pre-2022 versions, the workaround is shredding with
  `OPENJSON` and checking whether the key appears as a row.

## Key Takeaways

- `JSON_PATH_EXISTS(doc, path)` returns 1 if the path is present,
  0 if absent, and `NULL` if the document is SQL `NULL`.
- A property set to JSON `null` still counts as existing.
- It separates "missing" from "null", which `JSON_VALUE` alone
  cannot do in lax mode.
- Strict paths make `JSON_VALUE` error on missing data;
  `JSON_PATH_EXISTS` answers the same question without errors.
- It fits naturally in `WHERE` clauses and `CHECK` constraints.
