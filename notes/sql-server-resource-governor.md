# SQL Server Resource Governor

Resource Governor lets you stop one workload from starving another on the same SQL Server instance. You classify incoming sessions into workload groups, assign each group to a resource pool, and cap or guarantee CPU, memory, and I/O per pool — for example, so a reporting query cannot crush the OLTP application sharing the server.

## The Three Pieces

1. **Resource pools** define limits: `MIN_CPU_PERCENT`, `MAX_CPU_PERCENT`, memory grant percentages, and (Enterprise edition) I/O limits via `MIN_IOPS_PER_VOLUME` / `MAX_IOPS_PER_VOLUME`.
2. **Workload groups** sit inside pools and add per-request settings like `REQUEST_MAX_MEMORY_GRANT_PERCENT`, `REQUEST_MAX_CPU_TIME_SEC`, `MAX_DOP`, and `GROUP_MAX_REQUESTS`.
3. **A classifier function** runs at login and returns the workload group name for each session, based on things like `APP_NAME()`, `SUSER_SNAME()`, or host name.

## Configuring It

```sql
-- Pool for reporting: at most 30% CPU, guaranteed 10%
CREATE RESOURCE POOL ReportingPool
WITH (MIN_CPU_PERCENT = 10, MAX_CPU_PERCENT = 30,
      MIN_MEMORY_PERCENT = 10, MAX_MEMORY_PERCENT = 30);

CREATE WORKLOAD GROUP ReportingGroup
WITH (REQUEST_MAX_CPU_TIME_SEC = 120, MAX_DOP = 2)
USING ReportingPool;
GO

CREATE FUNCTION dbo.Classifier()
RETURNS SYSNAME
WITH SCHEMABINDING
AS
BEGIN
    DECLARE @group SYSNAME = 'default';
    IF APP_NAME() = 'ReportingApp'
        SET @group = 'ReportingGroup';
    RETURN @group;
END;
GO

ALTER RESOURCE GOVERNOR
WITH (CLASSIFIER_FUNCTION = dbo.Classifier);
ALTER RESOURCE GOVERNOR RECONFIGURE;
```

Changes only take effect after `ALTER RESOURCE GOVERNOR RECONFIGURE`, and the classifier applies to new sessions, not existing ones. The classifier must be fast and must not query tables — it runs on every login, and if it errors, sessions fall into the `default` group.

## Worked Example: What the Caps Mean

Server has 8 cores. `ReportingPool` has `MAX_CPU_PERCENT = 30`, `MIN_CPU_PERCENT = 10`; the default pool (OLTP) has no explicit cap.

- Reporting alone, server idle: it may exceed 30% — `MAX_CPU_PERCENT` is a cap only under contention; unused CPU is not wasted.
- OLTP and reporting both saturate the server: reporting is throttled to about 30% of CPU (roughly 2.4 cores' worth), OLTP gets the remaining ~70%.
- If a third pool also had `MIN_CPU_PERCENT = 10`, the guaranteed minimums (10 + 10 = 20%) must sum to at most 100%, or configuration is rejected.

Memory percentages refer to memory grants for query execution (sorts, hashes), not the buffer pool — Resource Governor does not cap how much data a workload caches.

## Limits to Know

- Enterprise edition feature (with some availability in Azure SQL Managed Instance); not in Standard edition on-premises.
- CPU caps are enforced per scheduler and are approximate over short intervals, not hard real-time limits.
- It governs the instance, not a single database; in Azure SQL Database, elastic pools and DTU/vCore limits play the equivalent role.

## Key Takeaways

- Pools set CPU/memory/I/O limits, workload groups refine per-request behavior, a classifier function routes sessions.
- `MAX_CPU_PERCENT` caps only under contention; idle capacity is still usable.
- The classifier runs at login, must be lightweight, and needs `RECONFIGURE` to apply.
- Memory limits cover query memory grants, not the buffer pool.
