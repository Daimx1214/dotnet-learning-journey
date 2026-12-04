# Database Snapshots

## The Problem

You need to test a destructive migration, try a risky data fix, or give a reporting query a stable point-in-time view — and be able to undo everything instantly. A full database backup and restore takes minutes to hours for a large database. A database snapshot is a read-only, point-in-time copy that is created in seconds and can be reverted just as fast.

A snapshot is a sparse file: at creation it is nearly empty and contains no data pages. The first time a page in the source database is modified after the snapshot, the original page is copied into the snapshot file (copy-on-write). So the snapshot only ever stores the pages that changed since it was taken.

## Creating and Reverting

```sql
-- Create a snapshot of ShopDB. The snapshot file starts almost empty.
CREATE DATABASE ShopDB_Snapshot_20261204
ON (NAME = ShopDB_Data, FILENAME = 'D:\Snapshots\ShopDB_Snapshot_20261204.ss')
AS SNAPSHOT OF ShopDB;
GO

-- The snapshot is read-only: use it for reporting or for testing a query.
SELECT COUNT(*) FROM ShopDB_Snapshot_20261204.dbo.Orders;

-- Revert the source database to the snapshot: undoes EVERYTHING
-- changed since the snapshot was taken. All other snapshots and the
-- transaction log are affected, so this is a deliberate, destructive act.
RESTORE DATABASE ShopDB FROM DATABASE_SNAPSHOT = 'ShopDB_Snapshot_20261204';
GO

-- Drop the snapshot when it is no longer needed.
DROP DATABASE ShopDB_Snapshot_20261204;
GO
```

## Worked Example: Size Growth

Database `ShopDB` is 10 GB (1,000,000 pages of 8 KB). Create a snapshot: the sparse file is about 64 KB — just the header. Then update 50,000 pages (roughly 400 MB of data) in the source database:

| Step | Snapshot file size |
|------|-------------------|
| At creation | ~64 KB (header only) |
| After updating 50,000 pages | 50,000 x 8 KB = ~400 MB |
| After updating the same 50,000 pages again | still ~400 MB (pages already copied once) |

Check the arithmetic: 50,000 pages x 8 KB = 400,000 KB = ~390.6 MiB, commonly quoted as ~400 MB. Updating the same pages a second time copies nothing new — the snapshot already holds their original versions. The snapshot only grows when *different* pages are modified. If every page in the 10 GB database were modified, the snapshot would grow to the full 10 GB.

## Limitations

- **Revert requires exclusive access**: all connections to the source database are dropped, and reverting also deletes the transaction log chain — take a full backup before reverting if you need point-in-time recovery afterwards.
- **Revert drops all other snapshots**: reverting to one snapshot deletes every other snapshot of that database, and the source database's full-text catalogs are dropped.
- **No snapshots of system databases**: `master`, `model`, `msdb` and `tempdb` cannot be snapshotted.
- **The source cannot be dropped or detached** while a snapshot exists, and the source cannot be taken offline while snapshots exist.
- **Performance cost**: every first write to a page after snapshot creation pays a copy-on-write (read the original page, write it to the snapshot file, then write the new page). On write-heavy workloads with several snapshots, this adds up.
- **Not a backup**: a snapshot lives on the same storage as the source. Disk corruption that kills the source kills the snapshot too. It is a safety net for logical mistakes, not a disaster-recovery strategy.

## When to Use It

- Before a risky migration or data fix: snapshot, run the change, revert if it goes wrong — seconds instead of a restore.
- Reporting on a stable point-in-time copy while the source keeps changing.
- Testing: point a test run at the snapshot so tests cannot modify production data (they cannot write to it at all).
- Never as a replacement for backups, and never keep snapshots around long-term: they grow with every changed page and slow down writes.

## Key Takeaways

- A database snapshot is a read-only, point-in-time copy stored as a sparse file; pages are copied into it only on first modification (copy-on-write).
- In the worked example, a 10 GB database's snapshot starts at ~64 KB and grows to ~400 MB after 50,000 pages (8 KB each) are modified.
- `RESTORE DATABASE ... FROM DATABASE_SNAPSHOT` reverts the source instantly but drops all other snapshots and breaks the log chain — back up first.
- Snapshots are not backups: they share storage with the source and do not survive disk failure.
- Use them as a short-lived safety net around risky changes, then drop them; long-lived snapshots grow and slow down writes.
