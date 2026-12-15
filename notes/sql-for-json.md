# SQL FOR JSON: Returning JSON from Queries

SQL Server's `FOR JSON` clause formats a query result as JSON text
directly in the database: handy for APIs needing a document shape, for
snapshots, and for passing structured data without hand-built strings.

## FOR JSON AUTO

`AUTO` derives the structure from the query shape: columns become
properties, and joined tables nest automatically based on column order.

```sql
SELECT c.CustomerId, c.Name, o.OrderId, o.Total
FROM Customers AS c JOIN Orders AS o ON o.CustomerId = c.CustomerId
WHERE c.CustomerId = 1
FOR JSON AUTO;
```

Output: `[{"CustomerId":1,"Name":"Ayesha","o":[{"OrderId":10,"Total":250.00},{"OrderId":11,"Total":90.00}]}]`

Nesting under alias `o` is inferred. `AUTO` is quick but gives limited
control over names and structure, and column order matters.

## FOR JSON PATH

`PATH` gives explicit control: aliases are property names, and a dot in
the alias creates nested objects.

```sql
SELECT CustomerId AS [customer.id], Name AS [customer.name],
       City AS [customer.address.city]
FROM Customers WHERE CustomerId = 1
FOR JSON PATH;
```

Output: `[{"customer":{"id":1,"name":"Ayesha","address":{"city":"Multan"}}}]`

`PATH` is the mode for real code: the shape is exactly what aliases say.

## Options: ROOT, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES

Options follow the mode, comma-separated:

```sql
SELECT CustomerId AS id, Name AS name FROM Customers
WHERE CustomerId = 1
FOR JSON PATH, ROOT('customer'), WITHOUT_ARRAY_WRAPPER;
```

- `ROOT('customer')` wraps the result: `{"customer":[{...}]}`.
- `WITHOUT_ARRAY_WRAPPER` removes the outer `[]` (use for one-row
  results). Combined above: `{"customer":{"id":1,"name":"Ayesha"}}`.
- `INCLUDE_NULL_VALUES` keeps `NULL` properties as JSON `null`; by
  default they are omitted, which can break clients expecting a stable shape.

## Nesting with subqueries

For one-to-many nesting, put a `FOR JSON` subquery in the select list;
its JSON embeds as a real nested array, not an escaped string:

```sql
SELECT c.CustomerId AS id, c.Name AS name,
    (SELECT o.OrderId AS id, o.Total AS total FROM Orders AS o
     WHERE o.CustomerId = c.CustomerId FOR JSON PATH) AS orders
FROM Customers AS c
FOR JSON PATH;
```

Output: `[{"id":1,"name":"Ayesha","orders":[{"id":10,"total":250.00},{"id":11,"total":90.00}]}]`

A customer with no orders gets `orders` omitted (subquery is `NULL`)
unless `INCLUDE_NULL_VALUES` is set on the outer query.

## Escaping and types

`FOR JSON` escapes strings correctly (quotes, backslashes, control
characters), so values cannot break out of the document as they can with
manual concatenation. Numbers, `bit`, and dates emit as JSON numbers,
`true`/`false`, and ISO 8601 strings. A column already containing JSON
text is escaped as a string unless wrapped in `JSON_QUERY(...)`.

## The counterpart: OPENJSON

Reading JSON back into rows is `OPENJSON`, shredding a document into a
table via a `WITH` clause of columns and paths:

```sql
SELECT id, name
FROM OPENJSON(@json)
WITH (id int '$.id', name nvarchar(100) '$.name');
```

Together they cover round-tripping structured data through SQL Server.

## Pitfalls

- Duplicate property names in `PATH` mode produce invalid output; keep
  aliases unique.
- Large results return in chunks to some clients; read the full stream.
- Omitting `INCLUDE_NULL_VALUES` silently changes the shape row by row.

## Key Takeaways

- `FOR JSON PATH` with dotted aliases gives precise control of shape;
  `AUTO` infers nesting from the query.
- `ROOT`, `WITHOUT_ARRAY_WRAPPER`, and `INCLUDE_NULL_VALUES` adjust
  wrapping and null handling.
- Nest via `FOR JSON` subqueries, escape safely by construction, and
  use `OPENJSON` for the reverse direction.
