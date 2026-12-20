# EF Core Sequences and HiLo Key Generation

Identity columns are the default way to generate primary keys, but they have
an awkward property: the value does not exist until the row is inserted, so
EF Core must round-trip to the database before it knows the key of a new
entity. Database sequences offer an alternative, and the HiLo algorithm
makes sequence-based keys efficient by allocating them in blocks.

## Database Sequences

A sequence is a standalone database object that hands out increasing
numbers on demand, independent of any table. EF Core models one with
`HasSequence` and can use it as a default value for a key property:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.HasSequence<int>("OrderNumbers")
        .StartsAt(1000)
        .IncrementsBy(1);

    modelBuilder.Entity<Order>()
        .Property(o => o.Id)
        .HasDefaultValueSql("NEXT VALUE FOR OrderNumbers");
}
```

You can also pull values explicitly in LINQ with
`EF.Functions.NextValueFor("OrderNumbers")` (SQL Server), which is handy
when several tables must share one numbering scheme — for example, invoice
numbers that stay unique across document types. Sequences are supported by
SQL Server, PostgreSQL, Oracle, and others; SQLite and MySQL do not have
them.

## The HiLo Algorithm

Calling the sequence for every insert is one extra round-trip per row. HiLo
amortizes that cost: EF Core fetches a block of values at once and hands
them out from memory.

- **Hi** is the block number, obtained from the sequence.
- **Lo** is the offset within the block, counted locally in the client.

With a block size of 10 and the sequence returning `hi = 5`, the client
generates keys 51–60 (roughly `hi * blockSize + lo`) without touching the
database. Only when the block is exhausted does it fetch the next `hi`.
Enable it per property:

```csharp
modelBuilder.Entity<Order>()
    .Property(o => o.Id)
    .UseHiLo("OrderNumbers"); // sequence increments by block size
```

EF Core creates the sequence with an increment equal to the block size
(default 10) so blocks handed to different application instances never
overlap. Because keys are known before insert, EF Core can build whole
object graphs with real foreign keys and batch inserts efficiently — no
waiting for the database to assign identities row by row.

## Gaps Are Normal

Sequence and HiLo keys will have gaps, and that is expected, not a bug:

- An application instance that allocates a block and shuts down wastes the
  unused values in it.
- Rolled-back transactions consume sequence values permanently; sequences
  are deliberately non-transactional so concurrent callers never block.
- Cached sequence values can be lost on a database restart.

If a business rule demands gapless numbering (some invoicing regulations
do), neither sequences nor identity columns qualify — you need a dedicated
counter row updated inside the transaction, accepting the serialization
that comes with it. For ordinary primary keys, gaps are harmless; keys must
be unique, not consecutive.

## When HiLo Helps

HiLo is worth it when you insert many entities and want client-side key
generation: bulk imports, building large graphs offline, or providers where
identity retrieval forces row-by-row inserts. It also makes keys predictable
in tests and lets entities have stable identity before `SaveChanges`.

The costs: keys are no longer strictly increasing with insertion time across
instances (instance A may hold block 51–60 while B inserts 61 first), and
someone reading the database sees gaps. If you rely on key order as a proxy
for creation order, add an explicit `CreatedAt` column instead.

## Key Takeaways

- Sequences are independent number generators; configure them with
  `HasSequence` and consume them via default SQL or `NextValueFor`.
- HiLo fetches a block of key values per sequence call (`UseHiLo`), so keys
  are known client-side before insert and inserts can batch.
- Gaps from unused blocks and rollbacks are normal; sequences are
  non-transactional by design.
- Use HiLo for insert-heavy workloads and shared numbering; do not use it
  where gapless or strictly ordered keys are required.
