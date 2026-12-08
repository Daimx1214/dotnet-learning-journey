# STRING_AGG and String Aggregation in SQL Server

Combining many rows into one delimited string — tags for a
project, skills for a person, order IDs for a customer — is
string aggregation. Before SQL Server 2017 the only way was
the `FOR XML PATH` hack; since 2017, `STRING_AGG` is the
built-in, readable answer.

## The Sample Data

```sql
CREATE TABLE ProjectTags (Project varchar(20), Tag varchar(20));

INSERT INTO ProjectTags VALUES
    ('Alpha', 'web'),
    ('Alpha', 'api'),
    ('Alpha', 'sql'),
    ('Beta',  'mobile');
```

## STRING_AGG

`STRING_AGG(expression, separator)` concatenates the values
for each group, and `WITHIN GROUP (ORDER BY ...)` controls the
order — without it, the order is undefined.

```sql
SELECT
    Project,
    STRING_AGG(Tag, ', ') WITHIN GROUP (ORDER BY Tag) AS Tags
FROM ProjectTags
GROUP BY Project;
```

| Project | Tags            |
|---------|-----------------|
| Alpha   | api, sql, web   |
| Beta    | mobile          |

Check: Alpha's tags sorted alphabetically are `api`, `sql`,
`web`, joined with `', '`. Beta has a single tag, so there is
no separator at all.

Separator handling worth knowing:

- `NULL` values are **ignored**, not rendered as empty strings
  or extra separators: `STRING_AGG` over `('a', NULL, 'b')`
  gives `'a, b'`.
- The separator is inserted only **between** values, never
  before the first or after the last.
- The result is `nvarchar(max)` / `varchar(max)` depending on
  the input type, so very long lists do not truncate at 8000
  characters the way an untyped concatenation would.
- To aggregate without grouping (one string for the whole
  table), omit `GROUP BY` — or aggregate over a filtered set
  in a scalar subquery.

A second common use is building a list per parent row with a
correlated subquery:

```sql
SELECT
    p.Project,
    (SELECT STRING_AGG(Tag, '; ') WITHIN GROUP (ORDER BY Tag)
     FROM ProjectTags t WHERE t.Project = p.Project) AS Tags
FROM (SELECT DISTINCT Project FROM ProjectTags) p;
```

## The Legacy Approach: FOR XML PATH

On SQL Server 2016 and earlier, the standard trick was to
abuse `FOR XML PATH('')` to concatenate rows, then strip the
leading separator with `STUFF`:

```sql
SELECT
    Project,
    STUFF((
        SELECT ', ' + Tag
        FROM ProjectTags t
        WHERE t.Project = p.Project
        ORDER BY Tag
        FOR XML PATH(''), TYPE
    ).value('.', 'nvarchar(max)'), 1, 2, '') AS Tags
FROM (SELECT DISTINCT Project FROM ProjectTags) p;
```

This returns the same two rows as `STRING_AGG`. The pieces:

- `FOR XML PATH('')` turns each row into an XML fragment with
  no element wrapper, so the fragments concatenate into one
  string.
- `, ' + Tag` puts the separator in front of every value, and
  `STUFF(..., 1, 2, '')` deletes the first two characters —
  the leading `', '`.
- `TYPE` plus `.value('.', 'nvarchar(max)')` extracts the
  result as text instead of XML. Without it, characters like
  `&`, `<`, and `>` come back XML-escaped (`&amp;`,
  `&lt;`, `&gt;`) — the classic bug in hand-rolled versions
  of this trick.

## STRING_AGG vs FOR XML PATH

| | STRING_AGG (2017+) | FOR XML PATH |
|---|---|---|
| Readability | One function call | Nested subquery plus STUFF |
| Ordering | `WITHIN GROUP (ORDER BY ...)` | `ORDER BY` inside the subquery |
| Special characters | Handled natively | Needs `TYPE` + `.value()` or `&` becomes `&amp;` |
| NULL values | Ignored | `', ' + NULL` is NULL — use `ISNULL` or the row vanishes |
| Performance | Single aggregation operator | Correlated subquery per group |

Use `STRING_AGG` on any supported version. Keep `FOR XML
PATH` only when the code must run on SQL Server 2016 or older,
or when you need its XML-specific behaviour.

## When to Use It

- Denormalised display lists: tags, skills, categories, or
  participant names shown on one line per entity.
- Building comma-separated ID lists for a report or an export.
- Composing dynamic SQL fragments (e.g. a column list for a
  `PIVOT`) from catalog data.
- Anywhere the old `FOR XML PATH` + `STUFF` pattern appears —
  replace it with `STRING_AGG` when the platform allows.

## Trade-Offs

- `STRING_AGG` has no built-in distinct option in SQL Server
  (unlike some other databases), so deduplicate first with a
  subquery or `GROUP BY` if the source has repeated values.
- Ordering is only guaranteed with `WITHIN GROUP (ORDER BY
  ...)`; without it the engine may return the values in any
  order.
- Aggregating huge lists can produce very large strings; there
  is no `STRING_AGG` equivalent of `TOP` — filter or cap the
  input rows first if the output must stay bounded.

## Key Takeaways

- `STRING_AGG(Tag, ', ') WITHIN GROUP (ORDER BY Tag)` is the
  modern way to concatenate grouped values; on the sample data
  Alpha gives `api, sql, web` and Beta gives `mobile`.
- `NULL` values are ignored, and the separator appears only
  between values, never at the ends.
- The pre-2017 approach is `FOR XML PATH('')` with `STUFF`
  to remove the leading separator, plus `TYPE` and `.value()`
  to stop `&` and `<` coming back XML-escaped.
- Always specify `WITHIN GROUP (ORDER BY ...)` — without it
  the order of the concatenated values is undefined.
- `STRING_AGG` has no DISTINCT option in SQL Server, so
  deduplicate the input first when the source can repeat a
  value.
