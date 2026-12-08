# JSON Functions in SQL Server

SQL Server has no native `JSON` data type (until SQL Server
2025), but it has stored JSON as `NVARCHAR` with a full set of
functions since 2016: read values out, shred documents into
rows, build documents from rows, and validate that a string is
well-formed JSON.

## Reading Values: JSON_VALUE and JSON_QUERY

`JSON_VALUE` extracts a scalar (string, number, boolean) from a
path. `JSON_QUERY` extracts an object or array — anything that is
not a scalar. Using the wrong one returns `NULL`: `JSON_VALUE`
on an object returns `NULL`, and `JSON_QUERY` on a scalar
returns `NULL`.

```sql
DECLARE @doc NVARCHAR(MAX) = N'{
  "orderId": 101,
  "customer": { "name": "Acme Trading", "tier": "Gold" },
  "items": [
    { "sku": "A-1", "qty": 2, "price": 49.99 },
    { "sku": "B-7", "qty": 1, "price": 149.99 }
  ],
  "shipped": true
}';

SELECT
    JSON_VALUE(@doc, '$.orderId')            AS OrderId,        -- 101
    JSON_VALUE(@doc, '$.customer.name')      AS CustomerName,   -- Acme Trading
    JSON_VALUE(@doc, '$.customer.tier')      AS Tier,           -- Gold
    JSON_VALUE(@doc, '$.items[0].sku')       AS FirstSku,       -- A-1
    JSON_VALUE(@doc, '$.shipped')            AS Shipped,        -- true
    JSON_QUERY(@doc, '$.customer')           AS CustomerObject, -- {"name":"Acme Trading","tier":"Gold"}
    JSON_QUERY(@doc, '$.items')              AS ItemsArray;     -- [{...},{...}]
```

Paths use `$.key` for objects, `$.key[0]` for array elements,
and lax mode by default: a missing path returns `NULL` instead
of an error. `STRICT` mode (`strict $.missing`) raises an error
instead, which is useful when a missing field is a bug rather
than an optional value.

## Shredding Documents: OPENJSON

`OPENJSON` turns a JSON document into a rowset. With a `WITH`
clause it maps paths to typed columns; without one it returns
`key`, `value`, and `type` for each property.

```sql
DECLARE @doc NVARCHAR(MAX) = N'{
  "orderId": 101,
  "items": [
    { "sku": "A-1", "qty": 2, "price": 49.99 },
    { "sku": "B-7", "qty": 1, "price": 149.99 }
  ]
}';

SELECT sku, qty, price, qty * price AS LineTotal
FROM OPENJSON(@doc, '$.items')
WITH (
    sku   VARCHAR(20) '$.sku',
    qty   INT         '$.qty',
    price DECIMAL(10,2) '$.price'
);
```

Result rows:

```
sku  qty  price   LineTotal
---  ---  ------  ---------
A-1  2    49.99   99.98
B-7  1    149.99  149.99
```

`OPENJSON` without `WITH` is the way to inspect an unknown
document: it returns one row per key, with `type` telling you
what each value is (0 = null, 1 = string, 2 = number, 3 =
boolean, 4 = array, 5 = object).

## Building Documents: FOR JSON PATH

`FOR JSON PATH` serializes a query result into a JSON document.
Column names become keys, and dotted names create nested
objects.

```sql
SELECT
    o.OrderId AS [orderId],
    c.Name    AS [customer.name],
    c.Tier    AS [customer.tier],
    o.TotalAmount AS [totalAmount]
FROM Sales.Orders o
JOIN Sales.Customers c ON c.CustomerId = o.CustomerId
WHERE o.OrderId = 101
FOR JSON PATH, WITHOUT_ARRAY_WRAPPER;
```

Result:

```json
{"orderId":101,"customer":{"name":"Acme Trading","tier":"Gold"},"totalAmount":249.99}
```

`WITHOUT_ARRAY_WRAPPER` returns a single object instead of a
one-element array. `FOR JSON AUTO` nests automatically from the
join structure but gives less control over key names, so `PATH`
is the usual choice. `JSON_MODIFY` updates a value inside a
document in place, and `ISJSON` validates a string — use it in a
`CHECK` constraint to stop malformed JSON from being stored.

## Worked Example

A real audit table stores event payloads as JSON and reports on
them without any application code:

```sql
CREATE TABLE Audit.Events (
    EventId INT IDENTITY(1,1) PRIMARY KEY,
    EventType VARCHAR(50) NOT NULL,
    Payload NVARCHAR(MAX) NOT NULL
        CONSTRAINT CK_Events_ValidJson CHECK (ISJSON(Payload) = 1)
);

INSERT INTO Audit.Events (EventType, Payload) VALUES
('OrderPlaced', N'{"orderId":101,"customerId":42,"total":249.99}'),
('OrderPlaced', N'{"orderId":102,"customerId":17,"total":59.50}'),
('OrderPlaced', N'{"orderId":103,"customerId":42,"total":89.00}');

SELECT
    JSON_VALUE(Payload, '$.orderId')    AS OrderId,
    JSON_VALUE(Payload, '$.customerId') AS CustomerId,
    CAST(JSON_VALUE(Payload, '$.total') AS DECIMAL(10,2)) AS Total
FROM Audit.Events
WHERE EventType = 'OrderPlaced'
  AND CAST(JSON_VALUE(Payload, '$.total') AS DECIMAL(10,2)) > 75;
```

Result rows:

```
OrderId  CustomerId  Total
-------  ----------  ------
101      42          249.99
103      42          89.00
```

The `CHECK (ISJSON(Payload) = 1)` constraint guarantees every
stored document parses, so the queries above never fail on
malformed input. For heavy filtering on a JSON field, add a
computed column over `JSON_VALUE` and index that column — an
index cannot be built directly on a `JSON_VALUE` expression in
a `WHERE` clause.

## Key Takeaways

- `JSON_VALUE` extracts scalars and `JSON_QUERY` extracts
  objects or arrays; using the wrong one silently returns
  `NULL`.
- `OPENJSON` with a `WITH` clause shreds a JSON array into
  typed rows, and without it returns key/value/type rows for
  inspection.
- `FOR JSON PATH` builds JSON from a query, with dotted column
  names creating nested objects.
- `ISJSON` validates a document — put it in a `CHECK`
  constraint so bad JSON can never be stored.
- Paths use lax mode by default (missing path returns `NULL`);
  use `strict` when a missing field is an error.
- In the worked example, filtering `Audit.Events` on the JSON
  `total` field returns orders 101 and 103, the two totals
  above 75.
