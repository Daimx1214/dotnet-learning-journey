# Always On Availability Groups (SQL)

An Availability Group (AG) keeps one primary replica and one or more secondary replicas of the same databases, with transaction log records shipped from the primary to the secondaries. It is SQL Server's main high-availability and disaster-recovery feature: if the primary dies, a secondary takes over, ideally without anyone noticing.

## Replicas and Commit Modes

Each database in the group lives on every replica, but only the primary accepts writes. Secondaries are kept up to date by log shipping that is continuous, not scheduled — the difference between the modes is only when the primary considers a transaction committed:

```sql
-- Synchronous commit: the primary waits for the secondary to harden the log.
-- Zero data loss, but every commit pays a network round trip.
ALTER AVAILABILITY GROUP [SalesAG]
MODIFY REPLICA ON 'SQL02' WITH (AVAILABILITY_MODE = SYNCHRONOUS_COMMIT);

-- Asynchronous commit: the primary commits immediately; the secondary catches up.
-- No latency penalty, but a failover can lose the last few transactions.
ALTER AVAILABILITY GROUP [SalesAG]
MODIFY REPLICA ON 'SQL03' WITH (AVAILABILITY_MODE = ASYNCHRONOUS_COMMIT);
```

The common shape is two synchronous replicas in the same datacenter (high availability, automatic failover) plus one asynchronous replica in a second datacenter (disaster recovery, manual failover). A synchronous secondary that falls behind can also block the primary — if it stops acknowledging, the primary stalls — so monitor the log send queue.

## Automatic Failover and Quorum

Automatic failover only happens when the primary and at least one synchronous secondary agree the primary is gone, which is why AGs need a quorum — a vote. With two replicas, a file-share witness or cloud witness provides the third vote so a single server failure cannot leave both sides thinking they are primary (a split brain). The rule of thumb: the cluster can survive the loss of any one voting member, but not two.

```sql
-- Planned failover (maintenance): no data loss, a few seconds of downtime.
ALTER AVAILABILITY GROUP [SalesAG] FAILOVER;

-- Forced failover (primary is dead): possible data loss, use only in a real outage.
ALTER AVAILABILITY GROUP [SalesAG] FORCE_FAILOVER_ALLOW_DATA_LOSS;
```

A planned failover is graceful: the primary finishes sending its log, then hands over. A forced failover is the emergency button — it can lose committed transactions, so it is for when the primary is truly gone, not for convenience.

## The Listener: One Name for the Whole Group

Applications never connect to a server name. They connect to the AG listener, a virtual network name with its own IP that always points at the current primary:

```sql
ALTER AVAILABILITY GROUP [SalesAG]
ADD LISTENER 'SalesListener' (
    WITH IP (( '10.0.1.50', '255.255.255.0' )),
    PORT = 1433
);
```

Connection string: `Server=SalesListener;Database=Sales;...`. After a failover, the listener's IP moves to the new primary and the same connection string keeps working. If your application caches DNS aggressively, set the listener's TTL low or use `MultiSubnetFailover=True` in the connection string so the driver tries all registered IPs.

## Readable Secondaries

Secondaries are not just standby copies — they can serve read-only queries, taking reporting load off the primary:

```sql
-- Allow read-only connections on this secondary.
ALTER AVAILABILITY GROUP [SalesAG]
MODIFY REPLICA ON 'SQL02' WITH (SECONDARY_ROLE (ALLOW_CONNECTIONS = READ_ONLY));

-- Connection string for reporting: the driver routes to a readable secondary.
-- Server=SalesListener;Database=Sales;ApplicationIntent=ReadOnly;
```

`ApplicationIntent=ReadOnly` tells the driver to send the connection to a readable secondary instead of the primary. Reads on a secondary can lag slightly behind the primary and can be blocked by the redo thread applying log records, so readable secondaries suit reports and dashboards, not data that must be current to the second.

## Key takeaways

- An AG replicates databases via the transaction log: one writable primary, one or more secondaries.
- Synchronous commit means zero data loss but commit latency; asynchronous means no latency but possible loss on failover.
- Automatic failover needs synchronous replicas plus quorum (a witness) so only one side can ever be primary.
- Applications connect to the listener name, not a server — the listener always points at the current primary.
- Readable secondaries with `ApplicationIntent=ReadOnly` offload reporting, at the cost of slight read lag.
