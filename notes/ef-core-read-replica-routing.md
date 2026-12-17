# Routing Reads to Replicas with EF Core

Most applications read far more than they write. Sending read-only queries to a read replica (Always On secondary, Azure SQL read scale-out, PostgreSQL standby) takes load off the primary — but EF Core has no built-in read/write splitting, so you route by choosing which connection a `DbContext` uses.

## Two Contexts or One Context, Two Connections?

The cleanest pattern is registering the same context type twice with different connection strings and resolving the right one per use case. With `IDbContextFactory<T>` you can also pick the connection string at creation time:

```csharp
builder.Services.AddDbContextFactory<AppDbContext>((sp, options) =>
{
    var routing = sp.GetRequiredService<DbRouting>();
    var connectionString = routing.UseReplica
        ? builder.Configuration.GetConnectionString("Replica")
        : builder.Configuration.GetConnectionString("Primary");
    options.UseSqlServer(connectionString);
});
```

A simpler variant many teams use: a `ReadOnlyDbContext` (same model, `QueryTrackingBehavior.NoTracking` by default) pointed at the replica, and the normal context pointed at the primary. Read services inject the read-only one; command handlers inject the primary one. The split is visible in the type system, which prevents accidental writes to a replica.

For Azure SQL / SQL Server Always On, a single connection string can also carry `ApplicationIntent=ReadOnly`, and the listener routes that connection to a readable secondary automatically.

## The Replication Lag Problem

Replicas apply changes asynchronously, so a read right after a write may not see it — the classic read-your-own-writes problem. Typical lag is milliseconds, but under load it can reach seconds.

Worked example: a user updates their profile name (write to primary at t=0), the page reloads and reads from a replica with 800 ms lag at t=200 ms, and shows the old name. The user thinks the save failed and retries.

Common fixes:

- **Read-your-writes window:** after a write, route that user's reads to the primary for a few seconds (e.g. a cookie or cache flag with a 5-second TTL).
- **Critical reads on primary:** checkout, balance, and permission checks always use the primary.
- **Lag-aware routing:** monitor replica lag (e.g. `sys.dm_hadr_database_replica_states`) and stop sending reads to a replica that is too far behind.

## What Belongs on the Replica

Good candidates: reports, search/list pages, dashboards, exports, and any heavy analytical query that would otherwise steal CPU and buffer pool from writes. Bad candidates: anything inside a write transaction, reads that must be current, and queries using features the replica restricts (a readable secondary is read-only — tempdb writes are allowed, user-database writes are not).

Also remember each context needs its own connection pool; two connection strings mean two pools, so size them accordingly instead of doubling the default.

## Failover and Health Checks

A replica can go down or fall far behind during a failover, so routing needs a fallback: if the replica connection fails or lag exceeds your threshold, send reads to the primary rather than erroring the request. The primary takes extra load briefly, but the application stays up.

Practical checks before trusting a replica with traffic:

- Query `sys.dm_hadr_database_replica_states` (SQL Server) or `pg_stat_replication` on the primary (PostgreSQL) to watch redo/replay lag, and alert when it passes a few seconds.
- Run a synthetic read (a cheap `SELECT 1` plus a known-row lookup) against the replica in your health checks.
- Make sure migrations and schema changes reach the replica before code that depends on new columns starts reading from it; during deploys, lag plus new code is a classic source of "invalid column name" errors.

Also test the routing itself: an integration test that writes through the primary context and asserts the read context is configured with the replica connection string catches the embarrassing failure mode where both silently point at the primary and the replica sits idle.

## Key Takeaways

- EF Core does not split reads/writes for you; route by connection string, a read-only context type, or `ApplicationIntent=ReadOnly`.
- Async replicas lag, so a read-after-write can return stale data.
- Keep critical reads on the primary and use a short read-your-writes window after writes.
- Send reports and list pages to the replica; monitor lag and stop routing when it grows.
- Fall back to the primary when the replica is down or lagging, and test that routing is really splitting traffic.
