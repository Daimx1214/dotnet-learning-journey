# SQL Server XML Support

SQL Server has a native `xml` data type plus the `FOR XML` clause and XQuery methods, so XML can be stored, queried, shredded into rows, and generated from relational data without leaving T-SQL. It is the right tool for semi-structured payloads, legacy integrations, and configuration blobs that still arrive as XML.

## The xml Data Type

A column or variable of type `xml` stores well-formed XML and validates it on insert:

```sql
DECLARE @doc xml = N'<order id="101">
    <customer>Ali</customer>
    <total>250.00</total>
</order>';

SELECT @doc;
```

Untyped XML (the default) accepts any well-formed document. **Typed XML** binds the column to an XML Schema Collection, which validates structure and data types on every write and lets the optimizer use the schema for better query plans:

```sql
CREATE XML SCHEMA COLLECTION OrderSchema AS N'
<xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema">
  <xs:element name="order">
    <xs:complexType>
      <xs:sequence>
        <xs:element name="customer" type="xs:string"/>
        <xs:element name="total" type="xs:decimal"/>
      </xs:sequence>
      <xs:attribute name="id" type="xs:int" use="required"/>
    </xs:complexType>
  </xs:element>
</xs:schema>';

CREATE TABLE Orders (Id int PRIMARY KEY, Payload xml(OrderSchema));
```

Typed XML costs more on writes (validation) and is worth it when the schema is stable and you query the XML often. For ad-hoc or schemaless payloads, untyped XML is the pragmatic choice.

## Generating XML with FOR XML

`FOR XML` turns a relational result set into XML. The four modes differ in how much control they give you:

| Mode | Output shape | Control |
| --- | --- | --- |
| `RAW` | One `<row>` element per row | Minimal |
| `AUTO` | Elements nested by table joins | Moderate |
| `EXPLICIT` | Fully shaped by a special query format | Total, but painful |
| `PATH` | You define the shape with column aliases | High, and readable |

`PATH` is the mode to reach for in new code — the column alias is the XPath of the value:

```sql
SELECT
    Id AS [@id],
    CustomerName AS [customer],
    Total AS [total]
FROM Orders
FOR XML PATH('order'), ROOT('orders');
```

```xml
<orders>
  <order id="101">
    <customer>Ali</customer>
    <total>250.00</total>
  </order>
</orders>
```

A column aliased with `@id` becomes an attribute; without `@` it becomes a child element; a `/` in the alias nests elements (`[address/city]`). `RAW` is fine for quick dumps, and `AUTO` is handy when a join should naturally nest — but `PATH` covers almost every real report or export.

## Querying XML with XQuery

The `xml` type exposes five methods. The three you will use daily are `value()`, `nodes()`, and `exist()`:

```sql
DECLARE @doc xml = N'<order id="101">
    <customer>Ali</customer>
    <total>250.00</total>
</order>';

-- value(): extract a single scalar, with an XQuery path and a SQL type.
SELECT @doc.value('(/order/@id)[1]', 'int') AS OrderId,
       @doc.value('(/order/customer)[1]', 'nvarchar(100)') AS Customer;

-- exist(): test whether a node exists (returns 1 or 0).
SELECT @doc.exist('/order/total[. > 200]') AS IsLargeOrder;

-- nodes(): shred XML into a rowset, one row per matching node.
DECLARE @orders xml = N'<orders>
    <order id="101"><total>250.00</total></order>
    <order id="102"><total>75.50</total></order>
</orders>';

SELECT
    t.c.value('@id', 'int') AS OrderId,
    t.c.value('total[1]', 'decimal(10,2)') AS Total
FROM @orders.nodes('/orders/order') AS t(c);
```

Two rules that catch everyone: `value()` requires a singleton — wrap the path in `[1]` or the query fails at runtime — and `nodes()` is used with `CROSS APPLY` when the XML lives in a table column rather than a variable.

## Shredding XML to Rows

The standard pattern for importing an XML document into relational tables is `nodes()` with `CROSS APPLY`:

```sql
CREATE TABLE IncomingOrders (Payload xml);

-- One row per <order> element, columns pulled out with value().
SELECT
    o.x.value('@id', 'int') AS OrderId,
    o.x.value('customer[1]', 'nvarchar(100)') AS Customer,
    o.x.value('total[1]', 'decimal(10,2)') AS Total,
    o.x.value('items/item[1]/@sku', 'nvarchar(50)') AS FirstSku
FROM IncomingOrders
CROSS APPLY Payload.nodes('/orders/order') AS o(x);
```

For deeply nested repeating elements, chain a second `CROSS APPLY ... nodes()` to shred the inner list (for example, each order's `<item>` elements into one row per item). This keeps the whole import in one set-based statement instead of a cursor or a row-by-row loop.

## Modifying XML and Indexing It

`modify()` updates XML in place with XML DML — insert, replace, or delete nodes:

```sql
DECLARE @doc xml = N'<order id="101"><total>250.00</total></order>';

SET @doc.modify('insert <customer>Ali</customer> as first into (/order)[1]');
SET @doc.modify('replace value of (/order/total/text())[1] with 275.00');
SET @doc.modify('delete (/order/customer)[1]');

SELECT @doc;
```

For performance, a **primary XML index** shreds the whole document into an internal table, and **secondary XML indexes** (PATH, VALUE, PROPERTY) speed up the three common query shapes: path lookups, value lookups, and property retrieval from a known node. Add them when an XML column is queried regularly; skip them for write-heavy, rarely-queried payloads, since they slow down inserts.

```sql
CREATE PRIMARY XML INDEX IX_Orders_Payload ON Orders (Payload);
CREATE XML INDEX IX_Orders_Payload_Path ON Orders (Payload)
    USING XML INDEX IX_Orders_Payload FOR PATH;
```

## Key Takeaways

- The `xml` type stores well-formed XML natively; typed XML adds schema validation via an XML Schema Collection.
- `FOR XML PATH` is the readable, controllable way to generate XML from relational data; use `@` aliases for attributes.
- `value()` extracts scalars (always wrap the path in `[1]`), `exist()` tests for nodes, and `nodes()` shreds XML into rows — combine it with `CROSS APPLY` for table columns.
- Shredding with `nodes()` plus `value()` turns an XML import into a single set-based statement.
- Add a primary XML index and secondary PATH/VALUE/PROPERTY indexes when an XML column is queried often; use `modify()` for in-place XML DML updates.
