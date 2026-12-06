# SQL Server Linked Servers

A **linked server** lets one SQL Server instance query another data
source as if it were local — another SQL Server, an Oracle database,
an Excel file, or any OLE DB provider. The remote tables appear in
four-part names (`server.database.schema.table`), so a query can join
local and remote data in one statement.

## Creating a Linked Server

```sql
-- 1. Register the remote server (SQL Server provider).
EXEC sp_addlinkedserver
    @server     = N'ReportingDB',
    @srvproduct = N'SQL Server';

-- 2. Map local logins to remote credentials.
--    Every local login connects as the same remote account.
EXEC sp_addlinkedsrvlogin
    @rmtsrvname  = N'ReportingDB',
    @useself     = 'FALSE',
    @locallogin  = NULL,              -- NULL = all local logins
    @rmtuser     = N'report_reader',
    @rmtpassword = N'...';

-- 3. Test it.
EXEC sp_testlinkedserver N'ReportingDB';
```

`@useself = 'TRUE'` instead impersonates the local login on the
remote server (Kerberos delegation — needs SPNs configured).
`@locallogin = NULL` with `@useself = 'FALSE'` maps *all* local
logins to one remote account, which is the common reporting setup.

## Querying Through It

```sql
-- Four-part name: server.database.schema.object
SELECT o.OrderId, o.Total, c.Name
FROM Orders o
JOIN ReportingDB.Sales.dbo.Customers c
  ON c.CustomerId = o.CustomerId
WHERE o.OrderDate >= '2026-01-01';

-- OPENQUERY: the whole query runs on the remote server.
-- Use it when the remote side can filter or aggregate better.
SELECT *
FROM OPENQUERY(ReportingDB,
    'SELECT CustomerId, SUM(Total) AS Revenue
     FROM Sales.dbo.Orders
     WHERE OrderDate >= ''2026-01-01''
     GROUP BY CustomerId');

-- OPENROWSET: ad-hoc, no linked server definition needed.
SELECT *
FROM OPENROWSET('SQLOLEDB', 'ReportingDB'; 'report_reader'; '...',
    'SELECT TOP 10 * FROM Sales.dbo.Orders');
```

## Four-Part Names vs OPENQUERY

| | Four-part name | OPENQUERY |
| --- | --- | --- |
| Where it runs | The local optimizer splits the work; remote filters may or may not be pushed down | Entirely on the remote server |
| Best for | Small remote lookups, joins with local tables | Aggregations and filters over large remote tables |
| Risk | The local server can pull the whole remote table across the network to join it | The query is a string — no parameterization, quoting is fiddly |

The classic performance trap is a four-part join that downloads
millions of remote rows to filter locally. If the remote table is
large, rewrite it as OPENQUERY so the filter and aggregation happen
remotely, or copy the needed rows into a local temp table first.

## Distributed Transactions

A statement that writes to a linked server inside a local
transaction is promoted to a **distributed transaction** coordinated
by MSDTC (Microsoft Distributed Transaction Coordinator). MSDTC must
be running and network-accessible on both servers, and the firewall
must allow its RPC traffic — otherwise the write fails with an
MSDTC error. Keep cross-server writes rare, and prefer a
service/queue or an ETL job over distributed transactions for
routine data movement.

## Security Notes

- A linked server login mapping is a standing credential: anyone
  who can query the linked server runs as that remote account.
  Scope the remote account to read-only and to the minimum objects
  it needs.
- `sp_addlinkedsrvlogin` with `@locallogin = NULL` grants every
  local login the remote access — check that this is really what
  you want before using it.
- Linked servers bypass the remote server's normal connection
  controls: the remote DBA sees one service account, not the
  individual users behind it, so auditing on the remote side loses
  the real user identity.
- `Ad Hoc Distributed Queries` (for OPENROWSET without a linked
  server) is disabled by default for a reason — it lets any query
  reach out to arbitrary providers. Enable it only where needed.

## When to Use Them — and When Not To

Use a linked server for occasional cross-server reads: a report
that joins a local table to a reference table on another server, or
a migration that copies data once. For routine, high-volume data
movement, use SSIS, replication, or an application-level sync
instead — linked servers are a query feature, not a data pipeline,
and they couple the two servers' availability together.

## Key Takeaways

- A linked server exposes a remote data source through four-part
  names, so one query can join local and remote tables.
- `OPENQUERY` runs the whole query remotely — use it when the
  remote side should filter or aggregate a large table.
- The classic trap is a four-part join that downloads millions of
  remote rows to filter locally.
- Cross-server writes inside a transaction promote to a distributed
  transaction, which needs MSDTC running on both servers.
- Linked servers are a query feature for occasional reads, not a
  data pipeline — use SSIS, replication or an app sync for routine
  movement.
