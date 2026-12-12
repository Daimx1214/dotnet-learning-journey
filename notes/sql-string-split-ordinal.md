# STRING_SPLIT with enable_ordinal in SQL Server 2022

`STRING_SPLIT` turns a delimited string into one row per piece. It
has existed since SQL Server 2016, but its output rows had no
guaranteed order and no position information, which made "give me
the first tag" impossible to write reliably. SQL Server 2022 added
the optional `enable_ordinal` argument, which adds a 1-based
`ordinal` column recording each piece's position in the original
string.

## Syntax

```sql
STRING_SPLIT(string, separator [, enable_ordinal])
```

The separator is a single character. Passing `1` as the third
argument enables the `ordinal` column (type `bigint`); omitting it,
or passing `0` or `NULL`, returns only the `value` column, exactly
as before. The flag must be a constant — a variable or column
raises an error.

## Worked Example

```sql
SELECT value, ordinal
FROM STRING_SPLIT('red,green,blue', ',', 1)
ORDER BY ordinal;
```

```text
value  ordinal
-----  -------
red    1
green  2
blue   3
```

The `ORDER BY ordinal` is still required: the ordinal records the
position, but the rows themselves may be returned in any order.
With position available, order-sensitive questions become easy —
the first item of each list, or rebuilding the string in order:

```sql
SELECT a.ArticleId, s.value AS FirstTag
FROM dbo.Articles AS a
CROSS APPLY STRING_SPLIT(a.Tags, ',', 1) AS s
WHERE s.ordinal = 1;

SELECT STRING_AGG(value, ',') WITHIN GROUP (ORDER BY ordinal)
FROM STRING_SPLIT('red,green,blue', ',', 1);
-- 'red,green,blue'
```

## Empty Pieces and NULL

Empty substrings are real rows, not skipped. Consecutive
separators, a trailing separator, and even an empty input string
all produce empty values, and the ordinal keeps their positions
honest:

```sql
SELECT value, ordinal
FROM STRING_SPLIT('a,,c', ',', 1)
ORDER BY ordinal;
-- a/1, ''/2, c/3

SELECT COUNT(*) FROM STRING_SPLIT('', ',', 1);    -- 1 (one empty row)
SELECT COUNT(*) FROM STRING_SPLIT(NULL, ',', 1);  -- 0 (no rows)
```

Filter with `WHERE value <> ''` if empty pieces are unwanted, and
remember that `CROSS APPLY` drops parent rows whose string is
`NULL` — use `OUTER APPLY` to keep them. Spaces are preserved too:
splitting `'red, green'` yields `' green'` with its leading space,
so trim when the data is human-typed.

## Pitfalls and When to Use

- Without `enable_ordinal` there is no ordering guarantee at all;
  code that appeared to work relied on an implementation detail.
- Even with the ordinal, add `ORDER BY ordinal` whenever output
  order matters.
- The separator is exactly one character; multi-character
  delimiters need a `REPLACE` to a placeholder character first.
- `STRING_SPLIT` needs database compatibility level 130 or higher,
  and the ordinal argument needs SQL Server 2022 or Azure SQL.
- Splitting is a workaround for unnormalized data; if you control
  the schema, a child table beats a comma-separated column.

## Key Takeaways

- `STRING_SPLIT(str, sep, 1)` adds a 1-based `ordinal` column
  (SQL Server 2022+).
- The ordinal records position, but `ORDER BY ordinal` is still
  needed to sort the output.
- Empty pieces are returned as empty-string rows; `NULL` input
  returns no rows.
- The separator is a single character and spaces are kept.
- It makes "first item" and order-preserving rebuilds reliable.
