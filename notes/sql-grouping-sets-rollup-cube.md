# GROUPING SETS, ROLLUP, and CUBE

A report usually needs the same aggregation at several levels:
per region and product, per region, and a grand total. Writing
one query per level and joining them is verbose and scans the
table repeatedly. `GROUP BY` extensions compute all the levels
in a single pass.

## The Sample Data

```sql
CREATE TABLE Sales (Region varchar(20), Product varchar(20), Amount int);

INSERT INTO Sales VALUES
    ('North', 'Widget', 100),
    ('North', 'Gadget', 150),
    ('South', 'Widget', 200),
    ('South', 'Gadget',  50);
```

## ROLLUP

`ROLLUP (Region, Product)` produces the detail rows, then a
subtotal for each region (with `Product` as NULL), then a grand
total (both NULL). It builds a hierarchy: each level drops the
rightmost column.

```sql
SELECT Region, Product, SUM(Amount) AS Total
FROM Sales
GROUP BY ROLLUP (Region, Product);
```

| Region | Product | Total |
|--------|---------|-------|
| North  | Widget  | 100   |
| North  | Gadget  | 150   |
| North  | NULL    | 250   |
| South  | Widget  | 200   |
| South  | Gadget  | 50    |
| South  | NULL    | 250   |
| NULL   | NULL    | 500   |

Check: North subtotal `100 + 150 = 250`, South subtotal
`200 + 50 = 250`, grand total `250 + 250 = 500`.

## CUBE

`CUBE (Region, Product)` produces every combination of the
grouping columns — the ROLLUP rows plus a subtotal per product
(with `Region` as NULL). For `n` columns, CUBE gives `2^n`
grouping levels.

```sql
SELECT Region, Product, SUM(Amount) AS Total
FROM Sales
GROUP BY CUBE (Region, Product);
```

The extra rows beyond ROLLUP are:

| Region | Product | Total |
|--------|---------|-------|
| NULL   | Widget  | 300   |
| NULL   | Gadget  | 200   |

Check: Widget total `100 + 200 = 300`, Gadget total
`150 + 50 = 200`. CUBE returns 9 rows in total: 4 detail, 2
region subtotals, 2 product subtotals, 1 grand total.

## GROUPING SETS

`GROUPING SETS` lists exactly the groupings wanted — no more,
no less. The ROLLUP above is equivalent to:

```sql
SELECT Region, Product, SUM(Amount) AS Total
FROM Sales
GROUP BY GROUPING SETS (
    (Region, Product),
    (Region),
    ()
);
```

Use it when the report needs a non-hierarchical mix, for
example subtotals by region and by product but no grand total:

```sql
GROUP BY GROUPING SETS ((Region), (Product))
```

## GROUPING() and GROUPING_ID()

The NULLs in subtotal rows are ambiguous: a NULL could be a
real NULL in the data or a subtotal marker. `GROUPING(column)`
returns 1 when the column is NULL because it was aggregated
away, and 0 otherwise. `GROUPING_ID(a, b)` packs those bits
into one number: `GROUPING(Region) * 2 + GROUPING(Product)`.

```sql
SELECT
    Region, Product,
    SUM(Amount) AS Total,
    GROUPING(Region)  AS IsRegionTotal,
    GROUPING(Product) AS IsProductTotal,
    GROUPING_ID(Region, Product) AS GroupingId
FROM Sales
GROUP BY CUBE (Region, Product);
```

| Region | Product | Total | IsRegionTotal | IsProductTotal | GroupingId |
|--------|---------|-------|---------------|----------------|------------|
| North  | Widget  | 100   | 0             | 0              | 0          |
| North  | NULL    | 250   | 0             | 1              | 1          |
| NULL   | Widget  | 300   | 1             | 0              | 2          |
| NULL   | NULL    | 500   | 1             | 1              | 3          |

With `GROUPING()` you can label rows cleanly instead of
guessing from NULLs:

```sql
SELECT
    CASE WHEN GROUPING(Region) = 1 THEN 'ALL REGIONS' ELSE Region END AS Region,
    CASE WHEN GROUPING(Product) = 1 THEN 'ALL PRODUCTS' ELSE Product END AS Product,
    SUM(Amount) AS Total
FROM Sales
GROUP BY ROLLUP (Region, Product);
```

## When to Use It

- Reports and dashboards that need detail rows plus subtotals
  and a grand total from one query.
- `ROLLUP` for hierarchical dimensions (year, quarter, month;
  country, region, city).
- `CUBE` for cross-tab reports where every combination of
  dimensions needs a subtotal.
- `GROUPING SETS` when the exact set of levels is known and
  ROLLUP or CUBE would compute unneeded combinations.

## Trade-Offs

- CUBE grows exponentially with the number of columns
  (`2^n` groupings), so it is only practical for a handful of
  dimensions.
- The extra grouping levels are computed in one scan, but the
  sort/hash work still grows with the number of groupings —
  profile before adding CUBE to a large fact table.
- `GROUPING SETS` with many sets is still one scan, but each
  set is effectively a separate aggregation under the hood.

## Key Takeaways

- `ROLLUP (Region, Product)` gives detail rows, one subtotal
  per region, and a grand total — a hierarchy that drops the
  rightmost column at each level.
- `CUBE (Region, Product)` gives every combination: detail,
  region subtotals, product subtotals, and grand total (9 rows
  on the sample data, grand total 500).
- `GROUPING SETS` lists exactly the groupings wanted, e.g.
  `((Region, Product), (Region), ())` is the ROLLUP above.
- `GROUPING(column)` returns 1 on a subtotal row and 0 on a
  detail row; `GROUPING_ID` packs those bits, so a grand total
  has id 3 for two columns.
- Use `GROUPING()` to label subtotal rows instead of relying
  on NULL, which is ambiguous when the data itself contains
  NULLs.
