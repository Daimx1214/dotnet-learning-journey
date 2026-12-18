# Blocking Chains in SQL Server

Blocking happens when one session holds a lock that another session needs, so the second session waits. It is a normal part of how SQL Server protects data — the problem is when blocking lasts long enough to stall the application, and one session at the head of the chain is holding everyone else up.

## Blocking vs Deadlock

These are often confused. In **blocking**, sessions wait in a queue: A holds a lock, B waits for A, C waits for B. It resolves on its own when the holder commits or rolls back. In a **deadlock**, two sessions each hold a lock the other needs, so neither can ever proceed; SQL Server detects the cycle and kills one session (the deadlock victim) with error 1205. Blocking is a line; deadlock is a circle.

## Finding Who Is Blocking Whom

`sys.dm_exec_requests` exposes the wait relationships for active requests. The `blocking_session_id` column tells you which session a request is waiting on (0 means not blocked):

```sql
SELECT
    r.session_id,
    r.blocking_session_id,
    r.wait_type,
    r.wait_time / 1000.0 AS wait_seconds,
    r.status,
    t.text AS sql_text
FROM sys.dm_exec_requests AS r
CROSS APPLY sys.dm_exec_sql_text(r.sql_handle) AS t
WHERE r.blocking_session_id <> 0
   OR r.session_id IN (SELECT blocking_session_id
                       FROM sys.dm_exec_requests
                       WHERE blocking_session_id <> 0);
```

## The Head Blocker

Follow the chain to its root: the **head blocker** is the session that blocks others but is not itself blocked. It is frequently not even running a query — a common culprit is an application that opened a transaction, updated a row, and then sat idle (waiting on user input, a slow API call, or a forgotten commit) while holding locks. That is why the query above also returns sessions that appear as someone's blocker: the head blocker may have no active request, so check `sys.dm_exec_sessions` and open transactions (`sys.dm_tran_session_transactions`) for sleeping sessions with open transactions.

## Fixing It

The real fix is almost always shorter transactions: do the slow work (validation, external calls) before `BEGIN TRANSACTION`, touch rows in a consistent order, and commit promptly. Missing indexes make it worse, because an update that scans a whole table takes far more locks than one that seeks to a few rows. Reading with `NOLOCK` is not a fix — it trades blocking for dirty reads of uncommitted data.

## KILL: Use With Caution

`KILL <session_id>` terminates a session and rolls back its transaction. Sometimes it is necessary to free a stuck head blocker, but it is not free: rolling back a large transaction can take as long as the work itself did, locks are held during rollback, and the application sees an error. Confirm the session is genuinely stuck (not a long-running legitimate batch job) and know whose session it is before killing it.

## Capturing Blocking Over Time

A single snapshot only shows blocking happening right now. For recurring complaints ("the app froze at 2 p.m."), capture the chain periodically into a table or use the Blocked Process Report via Extended Events, which records blocking chains that exceed a configured threshold. That history tells you whether the head blocker is always the same report query, the same application screen, or a nightly batch job overlapping with online traffic.

Wait types help confirm the diagnosis: `LCK_M_X` and `LCK_M_U` waits mean sessions are waiting on exclusive or update locks held by someone else, while `LCK_M_S` is a shared-lock wait, often a reader blocked by a writer. If the dominant waits are lock waits and the chain traces back to one head blocker, fixing that one session's transaction usually clears the whole pile-up.

## Key Takeaways

- Blocking is a queue that resolves when the holder finishes; a deadlock is a cycle SQL Server breaks by killing a victim.
- `sys.dm_exec_requests.blocking_session_id` maps the chain; the head blocker blocks others without being blocked itself.
- Sleeping sessions with open transactions are classic head blockers — check beyond active requests.
- Fix blocking with short transactions and good indexes; treat `KILL` as a last resort because rollback holds locks too.
