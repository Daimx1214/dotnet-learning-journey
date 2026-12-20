# Group Commit and fsync

A database that promises durability must get a transaction's log records
onto stable storage before telling the client "committed". On POSIX that
means calling `fsync` (or `fdatasync`) on the write-ahead log file. Doing
that once per transaction is correct but slow; **group commit** batches many
transactions behind a single flush, trading a tiny bit of latency for a
large gain in throughput.

## Why fsync per Transaction Is Slow

A plain `write()` only copies data into the OS page cache — fast, but the
data vanishes if the machine loses power. `fsync` forces the OS to push the
dirty pages to the device and wait until the device confirms the data is on
non-volatile media. That wait includes disk seek/rotation on HDDs (often
5–10 ms) and, even on SSDs, a flush of the device's own write cache.

If every transaction pays one fsync, throughput is capped at roughly
1 / fsync-latency: a 5 ms fsync means about 200 commits per second, no
matter how fast the CPU is. Worse, concurrent transactions queue up behind
each other's flushes.

## How Group Commit Works

1. Transactions append their log records to the WAL buffer and register as
   waiting for durability, instead of each calling `fsync` itself.
2. A leader (or a background flusher thread) waits a short window — or
   until enough transactions are queued — then issues **one** `fsync`
   covering all of their records.
3. When the flush completes, every transaction in the batch is acknowledged
   as committed at once.

```text
T1 ─┐
T2 ─┼─ append to WAL ── one fsync ── ack T1..T4 together
T3 ─┤
T4 ─┘
```

PostgreSQL (`commit_delay`, `commit_siblings`), MySQL/InnoDB, and most
other engines implement some form of this. With 50 transactions per batch
and a 5 ms flush, throughput jumps from ~200 to ~10,000 commits/second.

## The Durability/Latency Trade-off

Group commit does not weaken durability: no client is told "committed"
before the flush that covers its records completes. What it adds is
latency — a transaction may wait for the batching window (often well under
a millisecond to a few milliseconds) before its flush even starts. Under
load this is a clear win; under a single lonely transaction, the window is
pure added delay, so engines typically flush immediately when nobody else
is waiting.

The dangerous alternative is **asynchronous commit**: acknowledge first,
flush later. That is much faster, but a crash can lose transactions the
client was told succeeded. It is a legitimate choice only when the
application accepts losing the last moments of writes.

## fdatasync vs fsync, and the Write Cache Danger

- `fsync` flushes file data **and** metadata (size, timestamps).
- `fdatasync` flushes data plus only the metadata needed to read it back
  (such as file size), skipping things like mtime. For an append-only WAL
  it is usually sufficient and slightly cheaper.

Both rely on the storage device honouring flush commands. A disk or SSD
with a volatile write cache that acknowledges writes before they reach
flash/platter can silently break every durability guarantee — the OS did
its part, the hardware lied. This is why serious setups use drives with
power-loss protection (capacitor-backed cache) or disable volatile write
caching. Virtualised and consumer storage deserves extra suspicion here.

## Key Takeaways

- `write()` alone is not durable; `fsync`/`fdatasync` is what survives a
  power loss, and it is comparatively slow.
- One fsync per transaction caps commit throughput at about
  1 / fsync-latency.
- Group commit batches many transactions behind one flush, keeping full
  durability while multiplying throughput, at the cost of a small batching
  delay.
- Async commit is faster still but can lose acknowledged transactions.
- All of this assumes the device honours flushes; volatile write caches
  without power-loss protection undermine durability silently.
