# Write-Ahead Logging (WAL)

Write-ahead logging is the durability technique behind almost every serious
database. The rule is simple: before a change is applied to the data files,
a description of that change is appended to a sequential log on disk. If the
process crashes at any point, the log contains enough information to
reconstruct a consistent state — committed work is replayed, uncommitted
work is rolled back.

## Log Before Apply

Updating a database page in place is dangerous: a crash halfway through
writing a page leaves it torn, half old and half new. WAL avoids depending
on those writes. The sequence for a transaction is:

1. Append log records describing each change to the WAL.
2. Flush (fsync) the log to durable storage.
3. Only then acknowledge the commit to the client.
4. Apply the changes to the actual data pages later, lazily, in the
   background.

Because the log write is sequential append, it is far cheaper than random
writes to data pages, and step 2 is the moment a transaction becomes
durable. The data files can lag behind; they are essentially a cache of the
log's contents.

## LSN: Log Sequence Numbers

Every log record is identified by a Log Sequence Number (LSN), a
monotonically increasing value that is usually the byte offset of the record
in the log. Each data page stores the LSN of the last log record applied to
it (the page LSN). During recovery, the database compares the two: a log
record is reapplied to a page only if its LSN is greater than the page LSN,
which makes replay idempotent — running recovery twice gives the same
result as running it once.

LSNs also define ordering across the system. In replication, a standby
reports the LSN it has replayed up to, so the primary knows exactly how far
behind it is.

## Redo and Undo

Recovery after a crash has two jobs, often described by the ARIES algorithm
used in various forms by real databases:

- **Redo:** replay log records for changes that were committed but may not
  have reached the data pages yet. Redo repeats history, including changes
  from transactions that later turn out to be uncommitted.
- **Undo:** roll back transactions that were in flight at the crash and
  never committed, using the before-images stored in their log records.

Redo-first-then-undo is deliberate: it returns every page to exactly the
state it had at the crash moment, and only then removes the effects of
transactions that should not survive.

## Checkpoints

Without checkpoints, recovery would have to replay the log from the very
beginning. A checkpoint periodically flushes dirty pages to the data files
and writes a checkpoint record into the log marking a point before which
everything is safely on disk. Recovery then only needs to scan from the
last checkpoint forward, and log segments older than the checkpoint can be
recycled or archived.

Checkpoints are a trade-off: frequent checkpoints mean faster recovery but
more write I/O during normal operation; infrequent ones do the opposite.
Databases tune this with settings like PostgreSQL's `checkpoint_timeout`
and `max_wal_size`.

## WAL in Real Databases

- **PostgreSQL** calls its log the WAL explicitly. It doubles as the
  replication stream: standbys replay the primary's WAL, and archiving WAL
  segments enables point-in-time recovery.
- **SQL Server** uses a transaction log with the same log-before-apply
  discipline. Log records carry LSNs, and full/differential/log backups are
  built around replaying log ranges.
- **SQLite** offers WAL journal mode, where readers do not block the writer
  and vice versa — a big concurrency win over the default rollback journal.

## Group Commit

Fsyncing the log for every single transaction would cap throughput at the
disk's fsync rate. Group commit batches several transactions that commit at
nearly the same time into one log flush: they all wait for the same fsync,
and all become durable together. A tiny delay (sub-millisecond to a few
milliseconds) buys a large increase in commit throughput, which is why
databases enable it by default.

## Key Takeaways

- WAL rule: append and flush the log record before applying the change and
  before acknowledging the commit.
- LSNs order log records and, compared against page LSNs, make recovery
  replay idempotent.
- Recovery redoes committed-but-not-flushed work, then undoes transactions
  that never committed.
- Checkpoints bound recovery time and let old log segments be recycled.
- Group commit amortizes one fsync across many concurrent transactions.
