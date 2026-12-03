# Plan Guides in SQL Server

## The Problem Plan Guides Solve

Sometimes a query runs with a bad plan and you cannot change the query text — a third-party application, a vendor stored procedure, or generated SQL from an ORM. A **plan guide** lets you attach query hints to a query you do not own, forcing the optimizer to use a specific plan shape without touching the application code.

## sp_create_plan_guide

`sp_create_plan_guide` creates the guide. You give it a name, the exact query text, the guide type, and the hints to apply:

```sql
EXEC sp_create_plan_guide
    @name = N'Guide_Orders_ByCustomer',
    @stmt = N'SELECT OrderId, Total FROM dbo.Orders WHERE CustomerId = @CustomerId',
    @type = N'SQL',
    @module_or_batch = NULL,
    @params = N'@CustomerId INT',
    @hints = N'OPTION (OPTIMIZE FOR (@CustomerId = 42))';
```

The `@stmt` text must match the incoming query **exactly** — same whitespace, same parameter names, same casing — or the guide never fires. That exact-match requirement is the most common reason a guide appears to do nothing.

## USE PLAN Hint

The strongest hint a guide can carry is `USE PLAN`, which forces a specific XML execution plan. Capture a good plan (from a plan cache or Query Store), then attach it:

```sql
EXEC sp_create_plan_guide
    @name = N'Guide_Orders_ForceSeek',
    @stmt = N'SELECT OrderId, Total FROM dbo.Orders WHERE CustomerId = @CustomerId',
    @type = N'SQL',
    @module_or_batch = NULL,
    @params = N'@CustomerId INT',
    @hints = N'OPTION (USE PLAN N''<ShowPlanXML>...</ShowPlanXML>'')';
```

`USE PLAN` is brittle: if the schema changes (an index is dropped, a column is renamed), the forced plan becomes invalid and the query fails with an error instead of falling back. Use it only when the schema is stable and you have no other option.

## OBJECT, SQL, and TEMPLATE Types

- **OBJECT** — the guide applies to a query inside a specific object, such as a stored procedure, function, or trigger. Supply the object name in `@module_or_batch` and the query text as it appears inside that object.
- **SQL** — the guide applies to a standalone batch or parameterized query submitted by the application. This is the most common type for ad-hoc and ORM-generated SQL.
- **TEMPLATE** — the guide applies to a query template and overrides its parameterization behavior. Used with `sp_create_plan_guide_from_handle` to force a parameterized query to be parameterized (or not), typically to fix parameter-sniffing issues in vendor code.

## When to Use Plan Guides

Use a plan guide when all three are true: the query is slow because of a bad plan, you cannot change the query or the application, and you have verified the forced plan is genuinely better across the parameter values the query actually receives. Good candidates are vendor applications, reporting tools, and ORMs that generate fixed SQL. Do not use a plan guide as a first resort — fixing the query, adding an index, or updating statistics is safer and survives schema changes.

## Validation and Removal

Check whether a guide is firing by looking at the execution plan: a plan produced by a guide shows the `PlanGuideDB` and `PlanGuideName` attributes. You can also query `sys.plan_guides` to list all guides in the database:

```sql
SELECT name, type_desc, is_disabled, scope_batch
FROM sys.plan_guides;

-- Test what plan the guide produces without running the query:
-- run the statement with SET SHOWPLAN_XML ON and inspect PlanGuideName.
```

Disable a guide temporarily with `sp_control_plan_guide N'DISABLE', @name = N'Guide_Orders_ByCustomer'`, re-enable it with `N'ENABLE'`, and remove it permanently with:

```sql
EXEC sp_control_plan_guide N'DROP', @name = N'Guide_Orders_ByCustomer';
```

Always validate after creating a guide: run the query, confirm the plan changed, and confirm the runtime improved — a guide that matches the wrong text silently does nothing, and a guide that forces a bad plan silently makes things worse.

## Key Takeaways

- Plan guides attach hints to queries you cannot change, typically third-party or ORM-generated SQL.
- `sp_create_plan_guide` requires the query text to match exactly, including whitespace and parameter names.
- `OPTION (USE PLAN ...)` forces a specific XML plan but fails hard if the schema changes.
- OBJECT guides target code inside a stored procedure or function; SQL guides target standalone batches; TEMPLATE guides control parameterization.
- Validate every guide by checking the plan's `PlanGuideName` attribute and measuring the runtime, and remove it with `sp_control_plan_guide N'DROP'`.
