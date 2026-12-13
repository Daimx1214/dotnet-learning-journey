# SQL Server SESSION_CONTEXT

`SESSION_CONTEXT` stores key/value pairs on the current database session.
It is the standard way to tell the database "who is acting" when many
application users share one SQL login — most importantly for Row-Level
Security.

## Setting and Reading Values

```sql
EXEC sp_set_session_context @key = N'UserId', @value = 42;

SELECT SESSION_CONTEXT(N'UserId');        -- 42 (as sql_variant)
SELECT CAST(SESSION_CONTEXT(N'UserId') AS int);
```

Keys are `sysname` (max 128 characters); values are `sql_variant`, so
numbers, strings, and dates all work, but you cast on the way out. Reading
an unset key returns `NULL`. Setting a key to `NULL` effectively clears it.

## The read_only Flag

```sql
EXEC sp_set_session_context @key = N'TenantId', @value = 7, @read_only = 1;
```

With `@read_only = 1`, the value cannot be changed again for the life of
the session — a second `sp_set_session_context` for that key raises an
error. This stops later code (or injected SQL) from swapping the tenant
mid-request. The trade-off: the connection cannot be reused for a different
tenant, which matters with pooling (below).

## Use with Row-Level Security

The application sets the tenant once per request; the security predicate
reads it for every row:

```sql
CREATE FUNCTION dbo.fn_TenantPredicate(@TenantId int)
RETURNS TABLE WITH SCHEMABINDING
AS RETURN
    SELECT 1 AS ok
    WHERE @TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS int);

CREATE SECURITY POLICY dbo.TenantPolicy
ADD FILTER PREDICATE dbo.fn_TenantPredicate(TenantId) ON dbo.Orders
WITH (STATE = ON);
```

If the context is not set, the cast yields `NULL`, the comparison is never
true, and the filter returns no rows — failing closed, which is what you
want.

## Connection Pooling Caveat

Session context belongs to the physical session, and ADO.NET connection
pooling reuses sessions across requests. SQL Server resets session context
when a pooled connection is reset (`sp_reset_connection`), so values set
without `read_only` do not leak into the next checkout in normal ADO.NET
pooling. But:

- A `read_only` value survives reset attempts in a way that makes the
  session unusable for a different value; ADO.NET detects this and the
  connection is discarded rather than reused, costing a fresh login.
- If you disable pooling reset or use a pooler that does not reset
  (some external poolers), values can leak between requests. Always set
  the context at the start of every request; never assume it is empty.

## Pitfalls

- Forgetting to set the context on one code path (a background job, a
  report) makes RLS hide all rows — confusing, but safe.
- `sql_variant` comparisons are type-sensitive: store `42` as an int and
  cast to int; storing `'42'` and casting still works, but mixing types
  across call sites invites bugs.
- Session context is per-session, not per-transaction; rolling back a
  transaction does not undo `sp_set_session_context`.

## Key Takeaways

- `sp_set_session_context` / `SESSION_CONTEXT(key)` store per-session
  `sql_variant` values.
- `@read_only = 1` locks a value for the session's life — strong, but it
  fights connection pooling.
- It is the usual carrier for tenant/user identity in Row-Level Security
  predicates, and unset context fails closed.
- Set it on every request checkout; never trust a pooled session to be clean.
