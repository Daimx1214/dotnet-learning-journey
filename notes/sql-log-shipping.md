# SQL Server Log Shipping

Log shipping is a SQL Server high-availability and disaster-recovery technique that keeps a secondary database in sync with a primary database by shipping transaction log backups on a schedule. It is simpler and cheaper than Always On Availability Groups, and it is a solid choice when a few minutes of potential data loss is acceptable.

## How It Works

Three SQL Server Agent jobs cooperate, in a strict sequence:

1. **Backup job (primary server):** backs up the primary database's transaction log to a shared folder on a schedule, for example every 15 minutes.
2. **Copy job (secondary server):** copies each new log backup file from the shared folder to a local folder on the secondary server.
3. **Restore job (secondary server):** restores the copied log backups onto the secondary database, in order, keeping it close to the primary.

```sql
-- The primary database must use FULL or BULK_LOGGED recovery model.
-- SIMPLE recovery model does not support log shipping.
ALTER DATABASE SalesDB SET RECOVERY FULL;
GO

-- Take a full backup first; log shipping starts from this baseline.
BACKUP DATABASE SalesDB
TO DISK = 'D:\Backups\SalesDB_Full.bak'
WITH INIT;
GO
```

The restore job applies log backups in sequence using the log sequence numbers (LSNs), so no log backup may be skipped or applied out of order.

## Recovery Point Objective (RPO)

The RPO — how much data you can lose — is determined by the backup frequency. If the backup job runs every 15 minutes, the secondary can lag the primary by up to 15 minutes plus copy/restore time, so the worst-case data loss is roughly 15 minutes of transactions. Run the backup job every 5 minutes for a tighter RPO, at the cost of more backup files and more Agent job activity. The copy and restore jobs usually run on the same schedule as the backup job, with a small delay (for example, 1 minute) so files exist before they are copied.

## Standby Modes: NORECOVERY vs STANDBY

When the restore job applies a log backup, the secondary database must be left in a state that allows further restores. There are two options:

| Mode | Readable? | Further restores? | Behaviour |
| --- | --- | --- | --- |
| `NORECOVERY` | No | Yes | Database is inaccessible; restores are fast because no undo work is needed. |
| `STANDBY` | Yes, read-only | Yes | A standby file records uncommitted transactions so users can query the database between restores; each restore must disconnect readers. |

```sql
-- NORECOVERY: secondary stays inaccessible, restores are fastest.
RESTORE LOG SalesDB
FROM DISK = 'D:\LogShip\SalesDB_202612011900.trn'
WITH NORECOVERY;

-- STANDBY: secondary is readable between restores.
RESTORE LOG SalesDB
FROM DISK = 'D:\LogShip\SalesDB_202612011900.trn'
WITH STANDBY = 'D:\LogShip\SalesDB_Standby.bak';
```

Choose `STANDBY` when the secondary doubles as a reporting database. Choose `NORECOVERY` when the secondary exists purely for disaster recovery and restore speed matters most.

## Setup: SSMS Wizard or T-SQL

The easiest setup is the SSMS wizard: right-click the primary database, then Tasks > Ship Transaction Logs. The wizard configures the backup share, the copy destination, the restore mode, and creates all three Agent jobs for you. For repeatable, scripted setups, use the stored procedures directly:

```sql
-- On the primary server: register the primary database for log shipping.
EXEC master.dbo.sp_add_log_shipping_primary_database
    @database = N'SalesDB',
    @backup_directory = N'D:\LogShip',
    @backup_share = N'\\PrimaryServer\LogShip',
    @backup_job_name = N'LSBackup_SalesDB',
    @backup_retention_period = 4320, -- minutes (3 days)
    @backup_threshold = 60,          -- alert if no backup for 60 min
    @threshold_alert_enabled = 1,
    @history_retention_period = 5760;

-- On the secondary server: register the secondary database.
EXEC master.dbo.sp_add_log_shipping_secondary_primary
    @primary_server = N'PrimaryServer',
    @primary_database = N'SalesDB',
    @backup_source_directory = N'\\PrimaryServer\LogShip',
    @backup_destination_directory = N'D:\LogShip',
    @copy_job_name = N'LSCopy_SalesDB',
    @restore_job_name = N'LSRestore_SalesDB',
    @file_retention_period = 4320,
    @monitor_server = N'MonitorServer',
    @monitor_server_security_mode = 1;
```

Always test the full setup on a non-production pair first, including a real failover, before relying on it.

## Monitoring

Log shipping writes its history to `msdb` on both servers. The key checks are the time since the last backup, the last copied file, and the last restored file.

```sql
-- On the monitor server (or primary): check the status of every log shipping pair.
SELECT
    primary_server,
    primary_database,
    last_backup_date,
    last_backup_file,
    DATEDIFF(MINUTE, last_backup_date, GETDATE()) AS minutes_since_last_backup
FROM msdb.dbo.log_shipping_monitor_primary;

-- On the secondary: check restore health.
SELECT
    secondary_server,
    secondary_database,
    last_copied_date,
    last_restored_date,
    DATEDIFF(MINUTE, last_restored_date, GETDATE()) AS minutes_since_last_restore
FROM msdb.dbo.log_shipping_monitor_secondary;
```

Configure alert thresholds in the wizard or the stored procedures: alert when no backup has occurred within the backup threshold (for example, 60 minutes), and alert when the restore lag exceeds the restore threshold. SQL Server Agent alerts (error 14420 for backup threshold, 14421 for restore threshold) are the standard way to surface these.

## Failover Steps

Log shipping failover is manual. When the primary is lost:

```sql
-- 1. On the secondary, copy and restore any remaining log backups that
--    never made it through the copy/restore jobs.
-- 2. Bring the secondary online by restoring the last log WITH RECOVERY.
RESTORE LOG SalesDB
FROM DISK = 'D:\LogShip\SalesDB_Last.trn'
WITH RECOVERY;
GO

-- 3. The database is now writable. Redirect the application connection
--    strings to the secondary server.
-- 4. Optionally, reverse the roles: set up log shipping back from the
--    new primary to the old primary once it is repaired.
```

Because failover is manual, document the runbook and rehearse it. An untested disaster-recovery plan is not a plan.

## Log Shipping vs Always On Availability Groups

| Feature | Log Shipping | Always On Availability Groups |
| --- | --- | --- |
| Data loss (RPO) | Minutes (backup interval) | Near zero with synchronous commit |
| Failover | Manual | Automatic with a listener |
| Readable secondary | Yes, with STANDBY (disconnects on restore) | Yes, readable secondary without disconnects |
| Editions | All editions | Enterprise (Basic AGs in Standard) |
| Complexity | Low, three Agent jobs | Higher, WSFC / cluster setup |
| Cost | Included in the licence | Enterprise licensing cost |
| Multiple secondaries | Yes | Yes, up to 8 |

Choose log shipping when the budget or edition rules out Availability Groups, when a few minutes of data loss is acceptable, and when manual failover is an acceptable trade for simplicity. Choose Availability Groups when near-zero data loss and automatic failover are required.

## Key Takeaways

- Log shipping syncs a secondary database using three Agent jobs: backup on the primary, copy to the secondary, restore on the secondary.
- The primary database must use the FULL (or BULK_LOGGED) recovery model; SIMPLE does not support log shipping.
- The RPO is set by the backup frequency: a 15-minute backup job means up to roughly 15 minutes of potential data loss.
- NORECOVERY keeps the secondary inaccessible but restores fastest; STANDBY makes it read-only for reporting at the cost of disconnecting readers on each restore.
- Monitor `msdb.dbo.log_shipping_monitor_primary` and `log_shipping_monitor_secondary`, and alert on backup and restore thresholds.
- Failover is manual: restore the last log WITH RECOVERY, redirect the application, and rehearse the runbook before you need it.
