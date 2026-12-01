# Extended Events (XEvents) in SQL Server

Extended Events (XEvents) is SQL Server's lightweight, highly configurable event-handling system for monitoring, troubleshooting, and performance analysis. It replaced SQL Trace / Profiler as the recommended tool: XEvents has far lower overhead, richer events, and a flexible target system for storing captured data.

## Core Concepts

An Extended Events session is built from four building blocks:

- **Events:** things that happen in the engine, such as `sql_statement_completed`, `sql_batch_completed`, `deadlock_graph`, or `wait_info`.
- **Actions:** extra data attached to each event occurrence, such as the SQL text, the client hostname, or the session id.
- **Predicates:** filters that decide which occurrences are kept, for example only statements with a duration above 100 milliseconds.
- **Targets:** where the captured events go, such as a `ring_buffer` (in memory), an `event_file` (on disk), or a `histogram` (aggregated counts).

## Creating a Session: Slow Queries

A classic first session captures completed statements that ran longer than 100 ms, with the SQL text attached:

```sql
CREATE EVENT SESSION [SlowQueries]
ON SERVER
ADD EVENT sqlserver.sql_statement_completed
(
    ACTION
    (
        sqlserver.sql_text,
        sqlserver.client_hostname,
        sqlserver.session_id,
        sqlserver.username
    )
    WHERE duration > 100000 -- duration is in microseconds: 100 ms = 100,000 us
)
ADD TARGET package0.ring_buffer
(
    SET max_memory = 4096 -- KB held in memory
)
WITH
(
    MAX_MEMORY = 4096 KB,
    EVENT_RETENTION_MODE = ALLOW_SINGLE_EVENT_LOSS,
    MAX_DISPATCH_LATENCY = 30 SECONDS,
    TRACK_CAUSALITY = ON,
    STARTUP_STATE = OFF
);
GO

ALTER EVENT SESSION [SlowQueries] ON SERVER STATE = START;
GO
```

A predicate on `duration` is the single most important performance decision: without it, the session captures every statement and the overhead (and the volume of data) grows fast.

## Persisting Events to a File

A `ring_buffer` is convenient for ad-hoc troubleshooting, but its contents vanish when the session stops or the server restarts. For production monitoring, write to an `event_file` target instead:

```sql
CREATE EVENT SESSION [SlowQueriesToFile]
ON SERVER
ADD EVENT sqlserver.sql_statement_completed
(
    ACTION (sqlserver.sql_text, sqlserver.session_id)
    WHERE duration > 100000
)
ADD TARGET package0.event_file
(
    SET filename = N'D:\XEvents\SlowQueries.xel',
        max_file_size = 100, -- MB per file
        max_rollover_files = 5
)
WITH (MAX_MEMORY = 4096 KB, EVENT_RETENTION_MODE = ALLOW_SINGLE_EVENT_LOSS);
GO
```

Old files roll over automatically once `max_rollover_files` is reached, so disk usage stays bounded.

## Reading Captured Events

### From the Ring Buffer

The ring buffer stores events as XML. Query it through the dynamic management view `sys.dm_xe_session_targets`:

```sql
SELECT
    target_data.value('(RingBufferTarget/event/@name)[1]', 'nvarchar(100)') AS event_name,
    target_data.value('(RingBufferTarget/event/@timestamp)[1]', 'datetime2') AS event_time,
    target_data.value('(RingBufferTarget/event/data[@name="duration"]/value)[1]', 'bigint') AS duration_us,
    target_data.value('(RingBufferTarget/event/action[@name="sql_text"]/value)[1]', 'nvarchar(max)') AS sql_text
FROM
(
    SELECT CAST(target_data AS XML) AS target_data
    FROM sys.dm_xe_session_targets AS t
    INNER JOIN sys.dm_xe_sessions AS s
        ON s.address = t.event_session_address
    WHERE s.name = 'SlowQueries'
      AND t.target_name = 'ring_buffer'
) AS rb
CROSS APPLY target_data.nodes('RingBufferTarget/event') AS n(target_data);
```

### From an Event File

Event files are read with `sys.fn_xe_file_target_read_file`, which returns one row per event as XML:

```sql
SELECT
    event_data.value('(event/@name)[1]', 'nvarchar(100)') AS event_name,
    event_data.value('(event/@timestamp)[1]', 'datetime2') AS event_time,
    event_data.value('(event/data[@name="duration"]/value)[1]', 'bigint') AS duration_us,
    event_data.value('(event/action[@name="sql_text"]/value)[1]', 'nvarchar(max)') AS sql_text
FROM sys.fn_xe_file_target_read_file
(
    'D:\XEvents\SlowQueries*.xel', -- wildcard reads all rolled-over files
    NULL, NULL, NULL
)
CROSS APPLY (SELECT CAST(event_data AS XML) AS event_data) AS x;
```

## Useful Built-In Sessions

SQL Server ships with the `system_health` session, which is always running. It captures deadlocks, severe errors, and long waits, and it is the first place to look when a production problem has already happened:

```sql
-- The most recent deadlock graph from system_health.
SELECT CAST(target_data AS XML) AS deadlock_xml
FROM sys.dm_xe_session_targets AS t
INNER JOIN sys.dm_xe_sessions AS s
    ON s.address = t.event_session_address
WHERE s.name = 'system_health'
  AND t.target_name = 'ring_buffer';
```

Other high-value events to know: `deadlock_graph` for deadlocks, `wait_info` (with a duration predicate) for wait analysis, `error_reported` for severity 16+ errors, and `query_post_execution_showplan` for the occasional plan capture (use sparingly, it is expensive).

## XEvents vs SQL Profiler / Trace

| Aspect | Extended Events | SQL Profiler / Trace |
| --- | --- | --- |
| Overhead | Very low, designed for always-on use | High; can noticeably slow a busy server |
| Filtering | Predicates evaluated before the event is written | Filters applied after capture |
| Targets | Ring buffer, file, histogram, ETW, live stream | Trace file or table only |
| Availability | All supported versions | Deprecated since SQL Server 2012 |
| Live viewing | SSMS Live Data viewer | Profiler GUI (deprecated) |

SQL Trace is deprecated and should not be used for new monitoring. If an old runbook still says "start a Profiler trace", replace it with an equivalent XEvent session.

## Live Data in SSMS

In SQL Server Management Studio, expand Management > Extended Events > Sessions, right-click a session, and choose "Watch Live Data". Events stream into the grid as they occur, which is ideal for watching a specific workload or reproducing a slow query interactively. Add a predicate first, or the live stream will flood the screen on a busy server.

## Key Takeaways

- Extended Events sessions combine events, actions, predicates, and targets; predicates are what keep overhead low.
- Capture slow statements with `sql_statement_completed` and a predicate such as `duration > 100000` (microseconds, so 100 ms).
- Use a `ring_buffer` target for ad-hoc troubleshooting and an `event_file` target for production monitoring that must survive restarts.
- Read captured events as XML through `sys.dm_xe_session_targets` for the ring buffer and `sys.fn_xe_file_target_read_file` for event files.
- The built-in `system_health` session is always running and is the first place to look for deadlocks and severe errors.
- XEvents is far lighter than the deprecated SQL Profiler/Trace and is the only supported monitoring approach going forward.
