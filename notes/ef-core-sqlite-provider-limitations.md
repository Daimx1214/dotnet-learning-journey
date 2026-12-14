# EF Core SQLite Provider Limitations

SQLite is an excellent embedded database and EF Core's SQLite provider is mature, but SQLite itself is a much smaller engine than SQL Server or PostgreSQL. Several features EF Core supports elsewhere simply do not exist in SQLite, and the provider works around them — sometimes visibly. Knowing these limits up front prevents surprise migration failures later.

## No Schemas, No Sequences

SQLite has no concept of schemas within a database file, so `HasDefaultSchema` and per-table schema names are not supported; everything lives in one namespace. It also has no sequence objects, so `HasSequence` and sequence-backed value generation are unavailable. Integer primary keys use SQLite's `INTEGER PRIMARY KEY` rowid alias with `AUTOINCREMENT`-style generation instead.

## Type Storage: TEXT for Dates and Decimals

SQLite has only a handful of storage classes (INTEGER, REAL, TEXT, BLOB), so the provider maps richer .NET types onto them:

- `DateTime` and `DateTimeOffset` are stored as TEXT in ISO 8601 format. Ordering and comparison work because the text format sorts correctly, but there is no native date arithmetic in the database, and some `DateTimeOffset` operations cannot be translated to SQL.
- `decimal` is stored as TEXT to preserve exact precision. That means aggregate and arithmetic operations on decimal columns cannot be done accurately by SQLite itself; EF Core may evaluate parts client-side or the query may fail to translate.
- `bool` is stored as INTEGER 0/1, `Guid` and `TimeSpan` as TEXT.

The practical rule: filtering and sorting on these columns is fine, but heavy server-side maths on decimals or dates is where SQLite shows its limits.

## Limited ALTER TABLE and Table Rebuilds

SQLite's `ALTER TABLE` supports only a small set of operations (rename table/column, add column, and in recent versions drop column). It cannot alter a column's type, add a foreign key to an existing table, or change a primary key. When a migration needs one of those changes, EF Core rebuilds the table: it creates a new table with the desired shape, copies the data across, drops the old table, and renames the new one.

Consequences worth knowing:

- Rebuilds on large tables are slow and need enough disk space for a second copy.
- Foreign keys referencing the rebuilt table must be handled carefully during the copy; EF Core scripts this, but hand-written migration SQL needs the same care.
- Some operations still cannot be expressed at all and the migration fails with a clear error rather than silently doing the wrong thing.

## No Rowversion Concurrency Token

SQL Server's automatically-updating `rowversion` has no SQLite equivalent, so `[Timestamp]` properties do not get database-generated values. For optimistic concurrency, use an application-managed token: a `Guid` (or `byte[]`) property marked `IsConcurrencyToken()`, whose value your code refreshes on every update — commonly in a `SaveChanges` interceptor:

```csharp
modelBuilder.Entity<Order>()
    .Property(o => o.Version)
    .IsConcurrencyToken();
```

```csharp
// In a SaveChangesInterceptor or before SaveChanges:
foreach (var entry in context.ChangeTracker.Entries<Order>())
{
    if (entry.State == EntityState.Modified)
        entry.Entity.Version = Guid.NewGuid();
}
```

EF Core then includes the original token value in the `WHERE` clause of the UPDATE, and a mismatch throws `DbUpdateConcurrencyException` exactly as with rowversion.

## Other Well-Known Limits

- No stored procedures; raw SQL is plain SQL text only.
- A single writer at a time: the whole database file is locked during a write transaction, so high write concurrency causes "database is locked" errors. WAL mode (`PRAGMA journal_mode=WAL`) helps readers coexist with one writer.
- Foreign key enforcement is a per-connection setting in SQLite; `Microsoft.Data.Sqlite` enables it by default in the connection string, but other tools opening the same file may not.
- Collations are limited to the built-ins (BINARY, NOCASE, RTRIM) unless custom collations are registered.

## Key Takeaways

- SQLite has no schemas and no sequences; integer keys use rowid-based generation.
- `DateTimeOffset`, `decimal`, `Guid`, and `TimeSpan` are stored as TEXT, which limits server-side arithmetic and translation.
- Limited `ALTER TABLE` means many migrations rebuild the whole table.
- There is no rowversion — use an application-managed concurrency token refreshed on save.
