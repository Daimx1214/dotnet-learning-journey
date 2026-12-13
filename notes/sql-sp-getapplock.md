# SQL Server sp_getapplock

`sp_getapplock` takes a named lock that is not tied to any table or row.
It is how you serialize a piece of application logic — "only one worker
runs the nightly import" — using the database as the coordinator.

## Basic Usage

```sql
DECLARE @result int;
EXEC @result = sp_getapplock
    @Resource = N'NightlyImport',
    @LockMode = 'Exclusive',
    @LockOwner = 'Session',
    @LockTimeout = 5000;   -- milliseconds

IF @result >= 0
BEGIN
    -- critical section here
    EXEC sp_releaseapplock @Resource = N'NightlyImport', @LockOwner = 'Session';
END
ELSE
    PRINT 'Could not acquire lock';
```

`@LockMode` is usually `Exclusive` (one holder) or `Shared` (many holders,
blocks Exclusive). The resource name is an arbitrary string up to 255
characters; lock identity is the name plus the current database.

## LockOwner: Session vs Transaction

- `@LockOwner = 'Session'` (default): held until `sp_releaseapplock` or
  the session ends. Releasing requires the same owner value.
- `@LockOwner = 'Transaction'`: released automatically at COMMIT/ROLLBACK.
  Requires an active transaction; calling it outside one errors.

Transaction-owned locks are safer for short critical sections because a
crash or forgotten release cannot strand the lock. Session locks suit
long-running jobs spanning many transactions — but then releasing in a
`finally`/cleanup path is on you.

Locks are re-entrant for the same session: acquiring a lock you already
hold succeeds and increments a count, so release the same number of times.

## Return Codes

`sp_getapplock` returns an int; always check it:

- `0` — lock granted immediately.
- `1` — lock granted after waiting.
- `-1` — timeout expired (`@LockTimeout` reached).
- `-2` — request canceled.
- `-3` — chosen as a deadlock victim.
- `-999` — parameter or other call error.

`@LockTimeout = 0` means "do not wait" (try-lock); `-1` waits forever,
which is rarely wise in application code.

## Versus SERIALIZABLE and Row Locks

`SERIALIZABLE` protects data you read; an applock protects a *process*,
including work that touches no common row (calling an external API,
generating a file, a job that must run once). Applocks also avoid the
range-lock blocking and deadlock profile of serializable scans. The cost:
applocks only coordinate code that cooperates by taking the same named
lock — ad-hoc queries ignore them completely.

## Pitfalls

- Forgetting `@LockOwner` on release: release must match the owner used to
  acquire, or it fails and the session lock lingers.
- Taking two applocks in opposite orders in different code paths deadlocks
  exactly like row locks; acquire in a consistent global order.
- Connection pooling: a session lock taken and not released returns to the
  pool with the connection. Release before returning the connection, or
  prefer transaction-owned locks.
- Different databases = different locks, even with the same resource name.

## Key Takeaways

- `sp_getapplock` / `sp_releaseapplock` provide named, cooperative locks
  for serializing application logic.
- `LockOwner` is `Session` (manual release) or `Transaction` (auto-release
  on commit/rollback).
- Check the return code: 0/1 granted, -1 timeout, -3 deadlock victim.
- Use applocks to guard processes; use isolation levels to guard data.
