# SQL Server Change Tracking

Change tracking is SQL Server's lightweight way of answering "which rows
changed since version X, and how?" without triggers or a full audit log.
It records only that a row changed and what kind of change it was
(insert, update, delete) — not the old and new values.

## Enabling it

Change tracking is switched on at the database level first, then per
table:

```sql
ALTER DATABASE ShopDb
SET CHANGE_TRACKING = ON
(
    CHANGE_RETENTION = 2 DAYS,
    AUTO_CLEANUP = ON
);

ALTER TABLE dbo.Products
ENABLE CHANGE_TRACKING
WITH (TRACK_COLUMNS_UPDATED = ON);
```

`CHANGE_RETENTION` says how long change information is kept (here 2
days); `AUTO_CLEANUP = ON` lets SQL Server delete information older than
the retention period. `TRACK_COLUMNS_UPDATED = ON` additionally records
which columns changed — useful when a sync only needs certain columns.

Every database has a version number that increments with each committed
change. The current version is read with:

```sql
SELECT CHANGE_TRACKING_CURRENT_VERSION() AS CurrentVersion;
```

## Reading changes with CHANGETABLE

A sync client stores the last version it processed, then asks for
everything after it:

```sql
DECLARE @lastVersion BIGINT = 1042;

SELECT
    p.Id,
    p.Name,
    p.Price,
    ct.SYS_CHANGE_OPERATION AS Operation,
    ct.SYS_CHANGE_VERSION AS ChangeVersion
FROM dbo.Products AS p
RIGHT JOIN CHANGETABLE(CHANGES dbo.Products, @lastVersion) AS ct
    ON ct.Id = p.Id;
```

`CHANGETABLE(CHANGES ...)` returns one row per changed row since the
given version, with `SYS_CHANGE_OPERATION` as `I`, `U`, or `D` and
`SYS_CHANGE_COLUMNS` (when column tracking is on) as a bitmask of changed
columns. A `RIGHT JOIN` is needed because deleted rows no longer exist in
the base table — their `SYS_CHANGE_OPERATION` is `D` and the product
columns come back NULL, which is exactly how the client learns to delete
its copy.

## The sync pattern

1. Client reads `CHANGE_TRACKING_CURRENT_VERSION()` and stores it as its
   baseline on first sync.
2. On each later sync it calls `CHANGETABLE(CHANGES ..., @lastVersion)`,
   applies the inserts/updates/deletes, then stores the new current
   version as the next `@lastVersion`.
3. Before trusting `@lastVersion`, it checks it is still valid:

```sql
SELECT CHANGE_TRACKING_MIN_VALID_VERSION(OBJECT_ID('dbo.Products'))
    AS MinValidVersion;
```

If `@lastVersion` is below the minimum valid version, the retention
window has passed and change information was cleaned up — the client
must do a full re-sync and take a fresh baseline instead of an
incremental one. This is the one failure mode to handle deliberately.

## Retention, cleanup, and change tracking vs CDC

- **Retention**: if a client syncs less often than `CHANGE_RETENTION`,
  it will hit the invalid-version case above. Set retention longer than
  the longest expected gap between syncs.
- **Cleanup**: with `AUTO_CLEANUP = ON`, SQL Server periodically removes
  expired change rows. Turning it off means change data grows until
  someone cleans it manually.
- **Overhead**: change tracking is synchronous but very cheap — it stores
  only the primary key, the operation, and the version, in internal
  tables maintained by the engine. No triggers, no extra writes from
  application code.

| Feature | Change tracking | Change data capture (CDC) |
|---|---|---|
| Records | That a row changed, and how (I/U/D) | The full before/after values of every change |
| Storage | Small internal tables | A change table per tracked table, mirroring its columns |
| Use case | Incremental sync ("what changed since X?") | Auditing, ETL, replaying history |
| Overhead | Very low | Higher — captures full row images |
| Needs SQL Agent | No | Yes (capture and cleanup jobs) |

## Key Takeaways

- Enable change tracking on the database, then per table, with a retention longer than your longest sync gap.
- `CHANGE_TRACKING_CURRENT_VERSION()` is the sync baseline; `CHANGETABLE(CHANGES ...)` returns everything after it.
- Deleted rows appear only via the `CHANGETABLE` side of a `RIGHT JOIN` with `SYS_CHANGE_OPERATION = 'D'`.
- Always check `CHANGE_TRACKING_MIN_VALID_VERSION` — an expired baseline means a full re-sync, not an incremental one.
- Change tracking records that a row changed; CDC records what the values were — pick change tracking for sync, CDC for audit.
