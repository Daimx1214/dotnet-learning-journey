# OFFSET/FETCH Pagination in SQL Server

Paging through a result set a page at a time is one of the most common query
shapes in web applications. SQL Server supports the standard
`OFFSET ... FETCH NEXT` syntax for this, but the convenience hides a
performance trap on deep pages. This note covers the syntax, the cost, and
the keyset alternative.

## Syntax: ORDER BY Is Required

`OFFSET/FETCH` is part of the `ORDER BY` clause, so an `ORDER BY` is
mandatory — you cannot page an unordered set, because "page 3" would be
meaningless:

```sql
SELECT Id, Title, CreatedAt
FROM dbo.Posts
ORDER BY CreatedAt DESC, Id DESC
OFFSET 40 ROWS          -- skip 40 rows
FETCH NEXT 20 ROWS ONLY; -- take one page of 20
```

For page number `@Page` (1-based) with page size `@PageSize`, the offset is
`(@Page - 1) * @PageSize`. Both values can be parameters or expressions,
which makes the syntax convenient from application code and EF Core, where
`Skip(n).Take(m)` translates to exactly this form.

## The Deep-Page Cost

The database cannot jump directly to row 100,000. To return
`OFFSET 100000 ROWS FETCH NEXT 20 ROWS ONLY`, it must produce and count
through the first 100,000 rows in order, then discard them. The cost of a
page is therefore O(offset + page size), and page 5,000 is dramatically
slower than page 1 even though both return 20 rows. An index matching the
`ORDER BY` avoids sorting, but the engine still walks every skipped index
entry.

This is fine for shallow paging (typical UIs rarely go past a few pages) and
painful for deep scrolling, exports, or APIs that let clients request
arbitrary offsets.

## Keyset (Seek) Pagination

Keyset pagination remembers the last row of the previous page and asks for
rows after it, turning each page into an index seek:

```sql
-- First page
SELECT TOP (20) Id, Title, CreatedAt
FROM dbo.Posts
ORDER BY CreatedAt DESC, Id DESC;

-- Next page, given @LastCreatedAt and @LastId from the previous page
SELECT TOP (20) Id, Title, CreatedAt
FROM dbo.Posts
WHERE (CreatedAt < @LastCreatedAt)
   OR (CreatedAt = @LastCreatedAt AND Id < @LastId)
ORDER BY CreatedAt DESC, Id DESC;
```

With an index on `(CreatedAt DESC, Id DESC)`, every page costs roughly the
same regardless of depth. The trade-offs: clients cannot jump to an
arbitrary page number, only move forward/backward from a cursor, and the
`WHERE` predicate gets more complex as sort keys multiply. For feeds,
infinite scroll, and APIs, that is usually a good bargain.

## Deterministic Ordering Needs a Tiebreaker

Both approaches break if the `ORDER BY` is not unique. If many rows share
the same `CreatedAt`, their relative order is unspecified and can change
between queries, so rows appear on two pages or none. Always append a
unique tiebreaker — typically the primary key — as the last sort column,
as in `ORDER BY CreatedAt DESC, Id DESC` above. The same tiebreaker must
appear in the keyset `WHERE` clause.

## Choosing Between Them

| | OFFSET/FETCH | Keyset/seek |
| --- | --- | --- |
| Jump to page N | Yes | No, cursor only |
| Deep page cost | O(offset) | ~O(page size) with index |
| Query complexity | Simple | Predicate per sort key |
| Best for | Admin grids, shallow paging | Feeds, APIs, infinite scroll |

## Key Takeaways

- `OFFSET/FETCH` requires `ORDER BY`; EF Core `Skip/Take` generates it.
- Deep offsets are O(offset): the engine scans and discards every skipped
  row, so late pages get slower and slower.
- Keyset pagination seeks from the last seen key and stays fast at any
  depth, at the cost of random page access.
- Always include a unique tiebreaker (usually the PK) in the ordering, or
  pages can overlap and skip rows.
