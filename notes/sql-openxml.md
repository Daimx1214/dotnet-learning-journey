# OPENXML in SQL Server: Shredding XML into Rows

OPENXML is SQL Server's original rowset function for turning XML into a relational
table. It predates the native `xml` type (SQL Server 2000), and while new code prefers
`.nodes()` or `OPENJSON`, it still fills legacy stored procedures.

## The three-step pattern

OPENXML works on an in-memory parsed document identified by an integer handle:

1. `sp_xml_preparedocument` parses the XML text and returns a handle.
2. `OPENXML(@handle, rowpattern, flags)` shreds it into rows.
3. `sp_xml_removedocument` releases the parsed document.

```sql
DECLARE @xml NVARCHAR(MAX) = N'
<Orders>
  <Order OrderID="1" Customer="Ana"  Total="59.50" />
  <Order OrderID="2" Customer="Bilal" Total="120.00" />
  <Order OrderID="3" Customer="Chen" Total="8.25" />
</Orders>';

DECLARE @idoc INT;
EXEC sp_xml_preparedocument @idoc OUTPUT, @xml;

SELECT OrderID, Customer, Total
FROM OPENXML(@idoc, '/Orders/Order', 1)
WITH (
    OrderID  INT           '@OrderID',
    Customer NVARCHAR(50)  '@Customer',
    Total    DECIMAL(10,2) '@Total'
);

EXEC sp_xml_removedocument @idoc;
```

The rowpattern selects one row per `<Order>`; `WITH` maps columns to relative XPaths:

```text
OrderID  Customer  Total
1        Ana       59.50
2        Bilal     120.00
3        Chen      8.25
```

Without a `WITH` clause, OPENXML returns the "edge table" (one row per node: `id`,
`parentid`, `nodetype`, `localname`, `text`) for walking unknown structures.

## Flags: attribute-centric vs element-centric

The third argument controls how columns without an explicit XPath pattern are matched:

- Flag `1` — attribute-centric: column `Customer` matches attribute `@Customer`.
- Flag `2` — element-centric: column `Customer` matches child element `<Customer>`.
- Flag `8` — OR in to also return unconsumed data in an `@mp:xmltext` overflow column.

With explicit patterns in the `WITH` clause (as above, `'@OrderID'`), the flag matters
less, but mixing styles is a common source of "why is this column NULL" bugs: if the
document stores values as elements and you pass flag 1 with bare column names, every
column comes back NULL with no error.

Element-centric version of the same data:

```sql
-- <Order><OrderID>1</OrderID><Customer>Ana</Customer><Total>59.50</Total></Order> ...
SELECT OrderID, Customer, Total
FROM OPENXML(@idoc, '/Orders/Order', 2)
WITH (OrderID INT, Customer NVARCHAR(50), Total DECIMAL(10,2));
```

Here bare column names work because flag 2 matches them to child elements.

## Pitfalls

- **Leaked handles.** `sp_xml_preparedocument` allocates memory in the server process
  that stays allocated until `sp_xml_removedocument` runs or the session ends. If an
  error path skips the remove call, repeated executions leak. Use `TRY...CATCH` and
  remove the document in both paths.
- **Handle scope.** The handle is only valid in the session that created it.
- **Namespaces** need the namespace argument to `sp_xml_preparedocument`, or XPath
  patterns silently match nothing.
- **Type conversion** follows the `WITH` clause; `Total="abc"` fails the whole query.

## Modern alternatives

For new code, the native `xml` type with `.nodes()`/`.value()` avoids handle management:

```sql
DECLARE @x XML = N'<Orders><Order OrderID="1" Customer="Ana" Total="59.50" /></Orders>';

SELECT
    o.value('@OrderID', 'INT')            AS OrderID,
    o.value('@Customer', 'NVARCHAR(50)')  AS Customer,
    o.value('@Total', 'DECIMAL(10,2)')    AS Total
FROM @x.nodes('/Orders/Order') AS t(o);
```

If the payload can be JSON, `OPENJSON` (SQL Server 2016+) is the modern counterpart,
with a familiar `WITH` clause.

## Key Takeaways

- OPENXML needs three steps: prepare document, shred with a rowpattern and `WITH`
  clause, remove document.
- Flag 1 is attribute-centric, flag 2 is element-centric; a mismatch yields silent
  NULLs.
- Always release the handle, including on error paths, or memory leaks in the server
  process.
- Prefer `.nodes()`/`.value()` for new XML code and `OPENJSON` for JSON payloads.
