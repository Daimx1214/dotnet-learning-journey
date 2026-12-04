# SQL Server Agent: Jobs and Alerts

## What SQL Server Agent Is

SQL Server Agent is the scheduling and automation service that ships with SQL Server (not available in Express edition, except for a limited subset). It runs **jobs** on a schedule or on demand: backups, index maintenance, data imports, report generation, cleanup tasks — anything you can express as a step. It also watches for **alerts**: conditions such as an error of a given severity, a performance counter crossing a threshold, or a WMI event, and responds by notifying an **operator** or launching a job.

Agent runs as a Windows service (`SQLSERVERAGENT`) and stores all its configuration in the `msdb` database. If the service is stopped, nothing runs — a common cause of "the backup didn't happen".

## Jobs, Steps, and Schedules

A **job** is a named unit of work owned by a login. It contains one or more **steps**, executed in order, each with its own success/failure action (go to the next step, quit the job reporting success, or quit reporting failure).

Step types include T-SQL (runs a script in a chosen database), SSIS package, PowerShell, CmdExec, and Analysis Services commands. A T-SQL step runs as the job owner by default; steps that touch the OS or the file system run under a proxy account with the needed permissions.

A **schedule** decides when the job starts: once, on a recurring pattern (daily at 02:00, every 15 minutes during business hours), when the Agent service starts, or when the CPU is idle. One job can have several schedules, and one schedule can be shared by several jobs.

```sql
-- Create a nightly backup job with one step and a daily schedule.
USE msdb;
GO

EXEC dbo.sp_add_job
    @job_name = N'Nightly Full Backup',
    @enabled = 1,
    @description = N'Full backup of the AppDb database every night.';

EXEC dbo.sp_add_jobstep
    @job_name = N'Nightly Full Backup',
    @step_name = N'Back up AppDb',
    @subsystem = N'TSQL',
    @command = N'BACKUP DATABASE [AppDb] TO DISK = N''D:\Backups\AppDb_Full.bak'' WITH INIT, COMPRESSION;',
    @database_name = N'AppDb',
    @on_success_action = 1,  -- Quit the job reporting success
    @on_fail_action = 2;     -- Quit the job reporting failure

EXEC dbo.sp_add_schedule
    @schedule_name = N'Every night 02:00',
    @freq_type = 4,           -- Daily
    @freq_interval = 1,       -- Every 1 day
    @active_start_time = 020000;

EXEC dbo.sp_attach_schedule
    @job_name = N'Nightly Full Backup',
    @schedule_name = N'Every night 02:00';

EXEC dbo.sp_add_jobserver @job_name = N'Nightly Full Backup';
GO
```

The frequency values are the part everyone looks up: `freq_type` 1 = once, 4 = daily, 8 = weekly, 16 = monthly, 32 = monthly relative, 64 = when Agent starts, 128 = when the CPU is idle. `active_start_time` is an integer in `HHMMSS` format, so 02:00 is `020000`.

## Operators and Failure Notification

An **operator** is a person (or a group mailbox) who receives notifications, with an email address, a pager address, and a net-send address. Create operators once, then point jobs and alerts at them:

```sql
USE msdb;
GO

EXEC dbo.sp_add_operator
    @name = N'DBA On-Call',
    @enabled = 1,
    @email_address = N'dba-oncall@example.com';

-- Notify the operator by email when this job fails.
EXEC dbo.sp_update_job
    @job_name = N'Nightly Full Backup',
    @notify_level_email = 2,              -- 2 = on failure only (1 = success, 3 = always)
    @notify_email_operator_name = N'DBA On-Call';
GO
```

Notification depends on Database Mail being configured and Agent's mail profile being set (Agent properties → Alert System → Mail session). Without that, the operator is configured but nothing is ever sent — a silent gap worth checking after setup.

## Alerts on Errors

An **alert** fires when a condition is met and can notify operators and/or start a job in response. The three alert types are:

| Type | Fires when | Example |
|------|-----------|---------|
| SQL Server event alert | An error of a given number or severity is raised | Severity 017–025 (resource/insufficient-memory errors), or error 823/824 (I/O errors) |
| Performance condition alert | A counter crosses a threshold | `SQLServer:Buffer Manager — Page life expectancy` below 300 seconds |
| WMI event alert | A WMI event occurs | A database file autogrows |

```sql
-- Alert the on-call DBA on any severity 20+ error (fatal errors).
USE msdb;
GO

EXEC dbo.sp_add_alert
    @name = N'Fatal SQL Server Errors (Severity 20+)',
    @message_id = 0,
    @severity = 20,
    @enabled = 1,
    @delay_between_responses = 60,   -- At most one notification per minute
    @include_event_description_in = 1;

EXEC dbo.sp_add_notification
    @alert_name = N'Fatal SQL Server Errors (Severity 20+)',
    @operator_name = N'DBA On-Call',
    @notification_method = 1;        -- 1 = email
GO
```

Severity 20 and above means a fatal error affecting the current process — the kind of thing you want a human to see immediately. Keep `delay_between_responses` set, or a storm of identical errors pages the operator once per error.

## History in msdb

Every job run is recorded in `msdb`. The views to know are `dbo.sysjobhistory` (one row per step run), `dbo.sysjobs`, and `dbo.sysjobactivity` (current running state). A useful check for last night's runs:

```sql
USE msdb;
GO

-- Most recent run of every job, with outcome and duration.
SELECT
    j.name AS JobName,
    h.step_name AS StepName,
    CASE h.run_status
        WHEN 0 THEN 'Failed'
        WHEN 1 THEN 'Succeeded'
        WHEN 2 THEN 'Retry'
        WHEN 3 THEN 'Canceled'
    END AS Outcome,
    msdb.dbo.agent_datetime(h.run_date, h.run_time) AS RunAt,
    h.run_duration AS DurationHHMMSS,
    h.message AS Message
FROM dbo.sysjobs AS j
JOIN dbo.sysjobhistory AS h
    ON h.job_id = j.job_id
WHERE h.instance_id IN (
    SELECT MAX(instance_id)
    FROM dbo.sysjobhistory
    GROUP BY job_id, step_id
)
ORDER BY RunAt DESC;
```

History is pruned by Agent's history settings (default: keep 100 rows per job, 1,000 rows total). Raise those limits on a busy server or the evidence for a failure disappears before anyone looks at it. Note that `run_duration` is stored as `HHMMSS`, not seconds — a run of 65 seconds shows as `101`, not `65`.

## Key Takeaways

- SQL Server Agent (in `msdb`) runs jobs on schedules and raises alerts; if its Windows service is stopped, nothing runs.
- A job is a sequence of steps (T-SQL, SSIS, PowerShell, CmdExec), each with its own on-success and on-failure action; schedules use `freq_type` codes (4 = daily) and `HHMMSS` start times.
- Operators are the notification targets — configure Database Mail and Agent's mail profile, or notifications are silently never sent.
- Alerts fire on error numbers/severities (severity 20+ is fatal), performance-counter thresholds, or WMI events, and can email an operator or start a job; set `delay_between_responses` to avoid alert storms.
- Job history lives in `msdb.dbo.sysjobhistory`; query it for the last run and outcome, and raise the history retention limits before failures age out.
- Notify on failure (`notify_level_email = 2`) for maintenance jobs — a backup job that fails silently is worse than no backup job at all.
