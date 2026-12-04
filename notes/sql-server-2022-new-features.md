# SQL Server 2022 New Features

## The Problem

SQL Server 2022 is the version most .NET teams deploy against today, and it changed several defaults that affect application code: Query Store is on by default, JSON handling got real functions, and parameter-sensitive plans are handled natively. This note covers the features that matter most to a .NET developer, with the exact behaviour to rely on.

## Query Store On by Default

In SQL Server 2022, Query Store is enabled by default for new databases. It captures query plans, runtime stats and wait stats, so a plan regression is visible and fixable without a trace:

```sql
-- Find the queries whose performance regressed most recently.
SELECT TOP 10
    q.query_id,
    qt.query_sql_text,
    rs.avg_duration AS avg_duration_us,
    rs.count_executions
FROM sys.query_store_query q
JOIN sys.query_store_query_text qt ON q.query_text_id = qt.query_text_id
JOIN sys.query_store_plan p ON p.query_id = q.query_id
JOIN sys.query_store_runtime_stats rs ON rs.plan_id = p.plan_id
ORDER BY rs.avg_duration DESC;
```

If a bad plan appears after a statistics update, force the previous good plan from Query Store instead of adding a hint to the application code:

```sql
EXEC sys.sp_query_store_force_plan @query_id = 42, @plan_id = 17;
```

## JSON Functions

SQL Server 2016 could shred JSON with `OPENJSON`, but 2022 adds the functions developers actually want: `JSON_PATH_EXISTS`, `JSON_OBJECT`, and `JSON_ARRAY`.

```sql
-- Check whether a path exists before reading it (returns 1 or 0).
SELECT JSON_PATH_EXISTS('{"customer": {"name": "Ayesha"}}', '$.customer.name');
-- Returns: 1

SELECT JSON_PATH_EXISTS('{"customer": {"name": "Ayesha"}}', '$.customer.phone');
-- Returns: 0

-- Build JSON from relational data, no string concatenation.
SELECT JSON_OBJECT(
    'id': OrderId,
    'total': Total,
    'customer': CustomerName
) AS OrderJson
FROM Orders WHERE OrderId = 1;
-- Returns: {"id":1,"total":1200,"customer":"Ayesha"}

-- Build a JSON array from rows.
SELECT JSON_ARRAY(1, 2, 3) AS Numbers; -- Returns: [1,2,3]
```

`ISJSON` (since 2016) still validates: `SELECT ISJSON('{"a":1}')` returns 1, `SELECT ISJSON('not json')` returns 0. Use it in a `CHECK` constraint to guarantee a column holds valid JSON.

## Parameter-Sensitive Plan Optimization (PSP)

The classic parameter-sniffing problem: a query with `@Status` runs fast for `'Completed'` (99% of rows) and terribly for `'Pending'` (1% of rows), or vice versa, because one cached plan serves both. PSP optimization stores multiple plans per query — one per "parameter sensitivity bucket" — and picks the right one at runtime based on the actual parameter values. It is on by default at compatibility level 160 (SQL Server 2022) and needs no code change:

```sql
-- Enable the 2022 compatibility level to get PSP optimization.
ALTER DATABASE ShopDB SET COMPATIBILITY_LEVEL = 160;
```

For a .NET app this removes a whole class of `OPTION (RECOMPILE)` hints and `OPTIMIZE FOR` workarounds that used to be pasted into EF Core raw SQL and stored procedures.

## Ledger Tables

Ledger tables make tampering evident: every row version is cryptographically chained, and a digest can be verified against an external store. Useful for audit-heavy domains (finance, healthcare) where "who changed this row and when" must be provable:

```sql
CREATE TABLE AccountLedger (
    AccountId INT PRIMARY KEY,
    Balance DECIMAL(18,2) NOT NULL
)
WITH (LEDGER = ON); -- append-only history + digest verification

-- The history table shows every previous version of every row.
SELECT * FROM AccountLedger_Ledger;
```

Ledger is not a replacement for temporal tables: temporal tables answer "what was the value on 1 March", ledger answers "has anyone tampered with the history". Both can be combined.

## Other Highlights

- **Contained availability groups**: an availability group can host its own logins and users, so a failover no longer orphans logins — a real fix for the classic AG login-sync headache.
- **Buffer pool parallel scan**: large scans use multiple threads, speeding up analytical queries on big tables.
- **Degree of parallelism feedback**: Query Store now tracks DOP feedback, so the engine can lower the DOP for queries that waste parallel workers.
- **Azure Synapse Link for SQL**: near-real-time replication to Synapse for analytics without ETL jobs.
- **`DATETIME` and `TIME` precision improvements** in `GENERATE_SERIES` (a table-valued function generating a number series, handy for gap-filling in reports):

```sql
SELECT value FROM GENERATE_SERIES(1, 5); -- Returns 1, 2, 3, 4, 5
```

## Key Takeaways

- Query Store is on by default in 2022: use it to find regressed queries and force good plans with `sp_query_store_force_plan` instead of editing application SQL.
- New JSON functions: `JSON_PATH_EXISTS` returns 1/0 for a path, `JSON_OBJECT` and `JSON_ARRAY` build JSON from relational data; `ISJSON` validates in `CHECK` constraints.
- Parameter-sensitive plan optimization (compatibility level 160) keeps multiple plans per query and picks by actual parameter values, removing most parameter-sniffing workarounds.
- Ledger tables cryptographically chain row history for tamper evidence; they complement temporal tables rather than replacing them.
- Contained availability groups fix the orphaned-login problem on failover, and `GENERATE_SERIES` fills gaps in reporting queries.
