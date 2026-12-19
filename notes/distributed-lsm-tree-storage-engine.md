# LSM-Tree Storage Engines

A log-structured merge-tree (LSM tree) is a storage design optimised for write-heavy workloads. Instead of updating data in place like a B-tree, it buffers writes in memory, flushes them to disk as immutable sorted files, and merges those files in the background. RocksDB, LevelDB, Cassandra, ScyllaDB, and HBase are all built on this idea.

## The Write Path

1. **Write-ahead log (WAL):** every write is first appended to a sequential log on disk, so it survives a crash even before it is stored anywhere else. Sequential appends are fast, even on spinning disks.
2. **Memtable:** the write is then inserted into an in-memory sorted structure (often a skip list). Reads check the memtable first, so recent writes are visible immediately.
3. **Flush:** when the memtable fills up, it is frozen and written out as an immutable sorted file — an SSTable (sorted string table) — and a fresh memtable takes over. The WAL entries it covered can then be discarded.

Updates and deletes are just new writes: an update writes a newer version of the key, a delete writes a tombstone marker. Nothing is modified in place, which is why writes are so fast — they are always appends and sequential file writes.

## SSTables and the Read Path

An SSTable stores key-value pairs sorted by key, usually in blocks with an index so a lookup can binary-search to the right block. Each SSTable also carries a bloom filter: a compact probabilistic structure that can say "this key is definitely not in this file" or "it might be". A point read checks the memtable, then SSTables from newest to oldest, skipping files whose bloom filter rules the key out, and returns the first (newest) version found — or nothing, if that version is a tombstone.

The cost is visible here: a read may have to consult several files, because the newest version of a key could be in any of them. Bloom filters keep that cheap for misses, but range scans must merge iterators across all files.

## Compaction

Left alone, SSTables would accumulate forever, slowing reads and wasting space on overwritten versions and tombstones. Compaction is the background process that merges SSTables into fewer, larger ones, dropping superseded versions and expired tombstones as it goes. Two classic strategies:

| Strategy | How it merges | Trade-off |
| --- | --- | --- |
| Size-tiered | Merges files of similar size when enough accumulate | Cheaper writes, but more space used and reads check more files |
| Leveled | Files organised in levels, each level ~10x the previous; merges keep levels non-overlapping | Reads check fewer files and space is tighter, but data is rewritten more often |

Cassandra offers both (size-tiered and leveled compaction); RocksDB defaults to a leveled scheme.

## The Three Amplifications

LSM tuning is a three-way trade-off, often called RUM (read, update, memory/space):

- **Write amplification:** how many bytes are physically written per byte of user data. Compaction rewrites data repeatedly, so this can be 10x or more under leveled compaction.
- **Read amplification:** how many files/blocks a read must touch. More unmerged files means more work per read.
- **Space amplification:** how much extra disk stale versions and tombstones occupy before compaction reclaims them.

You cannot minimise all three at once. Size-tiered compaction favours low write amplification; leveled favours low read and space amplification. The right choice depends on whether the workload is write-heavy (ingestion, time series, logs) or read-heavy.

## LSM Tree vs B-Tree

A B-tree (PostgreSQL, MySQL/InnoDB, SQL Server) updates pages in place, so reads touch one path down the tree and range scans are naturally ordered, but writes cause random I/O and page splits. An LSM tree turns writes into sequential I/O and absorbs huge write rates, at the price of background compaction load, read checks across files, and space overhead. Neither is "better" — they optimise opposite ends of the read/write spectrum.

## Operational Realities

Compaction is not free background magic: it consumes CPU and disk bandwidth that compete with foreground reads and writes. If writes arrive faster than compaction can merge files, uncompacted SSTables pile up, reads slow down, and some engines apply write stalls — deliberately throttling incoming writes until compaction catches up. That is backpressure inside the storage engine, and seeing write stalls in RocksDB or pending-compaction metrics in Cassandra means the disk or compaction settings cannot keep up with the write rate.

Tombstones deserve respect too. A delete only becomes real when compaction merges the tombstone with the older versions it shadows. Workloads that delete and reinsert the same keys repeatedly (queues modelled as tables are the classic example) can accumulate tombstones that every read must scan past, which is why Cassandra documentation warns against queue-like access patterns.

A useful mental model: an LSM tree trades background work and disk space for write speed. Every design choice inside it — memtable size, bloom filter bits per key, compaction strategy, level size ratio — moves cost between the foreground (reads and writes users wait on) and the background (compaction). When an LSM-backed system misbehaves, the first question is usually whether compaction is keeping up, because nearly every symptom (slow reads, disk filling, write stalls) traces back to unmerged files accumulating faster than they are merged.

## Key Takeaways

- Writes go WAL → memtable → immutable SSTable; nothing is updated in place, so writes are sequential and fast.
- Reads check newest-to-oldest, with per-file bloom filters skipping files that cannot contain the key.
- Compaction merges SSTables and reclaims space; size-tiered favours writes, leveled favours reads and space.
- Tune against write, read, and space amplification — improving one usually worsens another.
