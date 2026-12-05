# SQL Server String Functions

Strings are the messiest data in a database: comma-separated tags, names
with extra spaces, codes with prefixes. SQL Server's string functions let
you split, join, translate and clean them inside the query instead of
pulling rows into application code and looping there.

## STRING_SPLIT: Turning One Row into Many

`STRING_SPLIT` turns a delimited string into a table with one row per
piece. It is the standard way to pass a list into a query — for example a
comma-separated list of IDs from an API.

```sql
SELECT value AS Tag
FROM STRING_SPLIT('eco,sale,new', ',');
-- eco | sale | new

-- Join against it: find products whose tag list contains 'sale'
SELECT p.Id, p.Name
FROM Products p
CROSS APPLY STRING_SPLIT(p.TagsCsv, ',') s
WHERE s.value = 'sale';
```

Two things to know: the result has a single column named `value`, and the
order of the rows is **not guaranteed** (SQL Server 2022 adds an optional
`enable_ordinal` flag that returns an `ordinal` column if you need order).
Empty pieces are skipped by default — `'a,,b'` yields `a` and `b` only.

## STRING_AGG: Turning Many Rows into One

`STRING_AGG` is the inverse: it concatenates values from many rows into a
single string, with a separator, optionally ordered.

```sql
SELECT STRING_AGG(Tag, ', ') WITHIN GROUP (ORDER BY Tag) AS AllTags
FROM ProductTags
WHERE ProductId = 7;
-- 'eco, new, sale'

-- One row per product, tags aggregated
SELECT p.Name,
       STRING_AGG(t.Tag, '; ') WITHIN GROUP (ORDER BY t.Tag) AS Tags
FROM Products p
LEFT JOIN ProductTags t ON t.ProductId = p.Id
GROUP BY p.Id, p.Name;
```

`WITHIN GROUP (ORDER BY ...)` controls the order of the pieces; without
it the order is arbitrary. `STRING_AGG` ignores `NULL` values, and returns
`NULL` when there are no rows at all.

## CONCAT_WS and CONCAT: Joining Without the NULL Trap

`CONCAT` joins values and treats `NULL` as an empty string, unlike `+`,
where one `NULL` makes the whole result `NULL`. `CONCAT_WS` (concatenate
with separator) adds the separator only between non-null values.

```sql
SELECT CONCAT('A', NULL, 'B');            -- 'AB'   (+ would give NULL)
SELECT CONCAT_WS(', ', 'Lahore', NULL, 'Pakistan'); -- 'Lahore, Pakistan'
SELECT CONCAT_WS(' ', FirstName, MiddleName, LastName) AS FullName
FROM Customers;
-- MiddleName NULL -> 'Daim Ali', no double space
```

`CONCAT_WS` skips `NULL`s entirely, so it is the right tool for building
display strings from optional columns — addresses, full names, CSV lines.

## TRANSLATE and REPLACE: Character-Level Rewriting

`REPLACE` swaps one substring for another. `TRANSLATE` swaps individual
characters: the Nth character of the second argument is replaced by the
Nth character of the third.

```sql
SELECT REPLACE('hello world', 'world', 'SQL');   -- 'hello SQL'
SELECT TRANSLATE('2026-12-05', '-', '/');        -- '2026/12/05'
SELECT TRANSLATE('a-b_c', '-_', '  ');           -- 'a b c'

-- Strip characters: translate unwanted chars to a placeholder, then remove it
SELECT REPLACE(TRANSLATE('(0300) 123-4567', '()- ', '####'), '#', '');
-- '03001234567'
```

One `TRANSLATE` call replaces a chain of nested `REPLACE` calls when the
job is per-character (normalising punctuation, stripping symbols). It
does not do multi-character patterns — that is still `REPLACE` territory.

## TRIM, LTRIM and RTRIM: Cleaning Whitespace

`TRIM` removes leading and trailing characters (spaces by default, or a
set you specify). `LTRIM` and `RTRIM` remove from one side only.

```sql
SELECT TRIM('   padded   ');          -- 'padded'
SELECT TRIM('xx' FROM 'xxhelloxx');   -- 'hello'  (SQL Server 2017+)
SELECT LTRIM('   left');              -- 'left'
SELECT RTRIM('right   ');             -- 'right'

-- Clean data on import: compare trimmed values, not raw ones
SELECT * FROM Customers
WHERE TRIM(Email) = 'daim@example.com';
```

Trim on write, not only on read: a `CHECK` constraint or an insert-time
`TRIM` keeps dirty values out of the table in the first place.

## FORMAT: Display Formatting (Use Sparingly)

`FORMAT` renders numbers and dates with .NET format strings — handy for
reports, but it is slow (it loads the CLR) and culture-dependent, so keep
it out of hot queries.

```sql
SELECT FORMAT(1234567.89, 'N2');              -- '1,234,567.89'
SELECT FORMAT(1234567.89, 'C', 'en-US');      -- '$1,234,567.89'
SELECT FORMAT(GETDATE(), 'yyyy-MM-dd');        -- '2026-12-05'
SELECT FORMAT(0.25, 'P0');                    -- '25 %'
```

Prefer `CAST`/`CONVERT` for machine-readable output and reserve `FORMAT`
for the final presentation layer of a report.

## Worked Example: Cleaning and Rebuilding a Tag List

A product row stores tags as `' Eco, SALE , new ,eco '` — messy case,
spaces, and a duplicate. Clean it in one query:

```sql
SELECT STRING_AGG(value, ', ') WITHIN GROUP (ORDER BY value) AS CleanTags
FROM (
    SELECT DISTINCT LOWER(TRIM(value)) AS value
    FROM STRING_SPLIT(' Eco, SALE , new ,eco ', ',')
) t;
-- Result: 'eco, new, sale'
```

Step by step: `STRING_SPLIT` gives `Eco`, ` SALE `, ` new `, `eco `;
`TRIM` + `LOWER` normalises them to `eco`, `sale`, `new`, `eco`;
`DISTINCT` drops the duplicate `eco`; `STRING_AGG` joins them sorted.

## Key Takeaways

- `STRING_SPLIT` turns a delimited string into rows; its order is not
  guaranteed (use `enable_ordinal` on SQL Server 2022+ when order matters).
- `STRING_AGG` with `WITHIN GROUP (ORDER BY ...)` turns rows back into
  one delimited string, ignoring `NULL`s.
- `CONCAT` treats `NULL` as empty (unlike `+`); `CONCAT_WS` adds the
  separator only between non-null values — ideal for names and addresses.
- `TRANSLATE` swaps characters one-to-one and replaces a chain of
  `REPLACE` calls for per-character cleanup.
- `TRIM` (2017+) removes spaces or a chosen character set from both ends;
  trim on write to keep dirty data out of the table.
- `FORMAT` is for report display only: it is slow and culture-dependent,
  so keep it out of hot queries.
