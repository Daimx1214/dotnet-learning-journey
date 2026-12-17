# SQL Server Audit

SQL Server Audit records who did what on the server — logins, permission changes, reads of sensitive tables — into a tamper-evident trail you can review for security and compliance. It is built into the engine, so it captures activity from every application, including ad-hoc queries in SSMS that application-level logging would miss.

## Server Audit, Specifications, and Targets

Three objects work together:

1. **Server audit** defines where records go: a file (`.sqlaudit`), the Windows Security log, or the Application log. It also sets behavior on failure — `ON_FAILURE = CONTINUE`, `SHUTDOWN`, or `FAIL_OPERATION`.
2. **Server audit specification** selects server-level action groups, such as `FAILED_LOGIN_GROUP`, `SUCCESSFUL_LOGIN_GROUP`, and `SERVER_ROLE_MEMBER_CHANGE_GROUP`.
3. **Database audit specification** selects database-level actions, down to `SELECT`, `UPDATE`, `INSERT`, `DELETE` on a specific table by a specific principal.

```sql
CREATE SERVER AUDIT AuditSensitiveData
TO FILE (FILEPATH = 'D:\SQLAudit\', MAXSIZE = 100 MB,
         MAX_ROLLOVER_FILES = 10, RESERVE_DISK_SPACE = OFF)
WITH (QUEUE_DELAY = 1000, ON_FAILURE = CONTINUE);

CREATE SERVER AUDIT SPECIFICATION AuditLogins
FOR SERVER AUDIT AuditSensitiveData
ADD (FAILED_LOGIN_GROUP),
ADD (SERVER_ROLE_MEMBER_CHANGE_GROUP);

USE AppDb;
CREATE DATABASE AUDIT SPECIFICATION AuditCustomerReads
FOR SERVER AUDIT AuditSensitiveData
ADD (SELECT ON dbo.Customers BY public);

ALTER SERVER AUDIT AuditSensitiveData WITH (STATE = ON);
ALTER SERVER AUDIT SPECIFICATION AuditLogins WITH (STATE = ON);
ALTER DATABASE AUDIT SPECIFICATION AuditCustomerReads WITH (STATE = ON);
```

Nothing is recorded until the audit and its specifications are enabled with `STATE = ON` — a common reason an audit "exists" but produces no records.

## Reading the Trail

```sql
SELECT event_time, action_id, succeeded,
       server_principal_name, database_name,
       schema_name, object_name, statement
FROM sys.fn_get_audit_file('D:\SQLAudit\*.sqlaudit', DEFAULT, DEFAULT)
WHERE action_id = 'SL'; -- SELECT
```

Each record includes the time, principal, object, the statement text, and whether it succeeded, which makes it practical to answer "who read the Customers table last Tuesday, and from which application?"

## Worked Example: Sizing the Audit Files

Auditing `SELECT` on a busy table can generate a lot of records. Suppose the table gets 20,000 audited selects per hour and each record averages about 1 KB:

- Per hour: 20,000 × 1 KB ≈ 20 MB.
- Per day: 20 × 24 ≈ 480 MB.
- With `MAXSIZE = 100 MB` and `MAX_ROLLOVER_FILES = 10`, retention is 1 GB total — roughly 2 days of history before the oldest file rolls over.

So for compliance retention (often 90 days or more) you must archive files off-box regularly, and narrow the specification — audit a sensitive column's table for a specific role rather than `public` on everything — to keep volume sane. `QUEUE_DELAY` also matters: `0` makes auditing synchronous (safer, slower); the default 1000 ms batches writes for performance.

## Audit vs. Other Tools

- **Triggers** can log changes but add overhead to every write and can be disabled by anyone with enough rights; audit is engine-level and harder to bypass.
- **Extended Events** are better for performance troubleshooting; Audit is the compliance-grade record.
- **Change Data Capture / temporal tables** track data changes, not reads or logins.

## Key Takeaways

- A server audit defines the target; server and database specifications choose what to record.
- Records flow only after `STATE = ON` on the audit and each specification.
- Read files with `sys.fn_get_audit_file`; each record carries principal, object, and statement.
- Auditing busy tables grows fast — size rollover and archiving before enabling it.
