# EF Core EntityEntry and State: Controlling What SaveChanges Writes

Every tracked entity has an `EntityEntry` in the change tracker. It is
your window into what EF Core thinks about that entity: its `State`, and
for each property the `OriginalValue`, `CurrentValue`, and `IsModified`
flag. Understanding it explains most "why did EF update every column?"
surprises.

## The five states

- `Detached` — not tracked; `SaveChanges` ignores it.
- `Unchanged` — tracked, matches the database snapshot.
- `Added` — will be inserted.
- `Modified` — will be updated (only `IsModified` properties are written).
- `Deleted` — will be deleted.

When you load an entity with tracking, EF snapshots its values. At
`SaveChanges` (or an explicit `DetectChanges`), current values are
compared with the snapshot; changed properties get `IsModified = true`
and the entity becomes `Modified`.

## Inspecting an entry

```csharp
var product = await db.Products.FindAsync(1);
product.Price = 499m;

var entry = db.Entry(product);
Console.WriteLine(entry.State);                       // Modified
var price = entry.Property(p => p.Price);
Console.WriteLine(price.OriginalValue);               // e.g. 450
Console.WriteLine(price.CurrentValue);                // 499
Console.WriteLine(price.IsModified);                  // True
Console.WriteLine(entry.Property(p => p.Name).IsModified); // False
```

Only `Price` goes into the generated `UPDATE`, because only it is marked
modified. `OriginalValue` is also what optimistic-concurrency checks
compare against, and what you would log for an audit trail.

## Partial updates with Attach + IsModified

The classic disconnected scenario: an API receives `{ Id = 1, Price = 499 }`
and must update only `Price` without loading the row first.

```csharp
var stub = new Product { Id = 1, Price = 499m };
db.Products.Attach(stub);                 // tracked as Unchanged
db.Entry(stub).Property(p => p.Price).IsModified = true;
await db.SaveChangesAsync();
```

Generated SQL updates one column:

```sql
UPDATE [Products] SET [Price] = @p0 WHERE [Id] = @p1;
```

Setting `IsModified` on a property also flips the entity state to
`Modified` automatically. This pattern avoids a round-trip `SELECT` and
avoids overwriting columns the caller never sent.

## The whole-entity Modified pitfall

```csharp
db.Entry(stub).State = EntityState.Modified;   // marks EVERY property
```

This marks all properties as modified, so the `UPDATE` writes every
column — including ones left at their default values in the stub. If
`stub.Name` was never set, this overwrites the real name with `null` or
`""`. It is the single most common cause of "my partial update wiped
other fields" bugs. Prefer per-property `IsModified`, or load the entity
and assign only the fields that changed.

## Worked example: auditing changes

```csharp
foreach (var e in db.ChangeTracker.Entries()
             .Where(e => e.State == EntityState.Modified))
{
    foreach (var prop in e.Properties.Where(p => p.IsModified))
    {
        Console.WriteLine(
            $"{e.Entity.GetType().Name}.{prop.Metadata.Name}: " +
            $"{prop.OriginalValue} -> {prop.CurrentValue}");
    }
}
```

With the price change above this prints exactly one line:
`Product.Price: 450 -> 499`. Run it before `SaveChanges`, because after a
successful save the snapshot is refreshed and `OriginalValue` equals the
new value.

## Key Takeaways

- `EntityEntry` exposes `State` plus per-property `OriginalValue`,
  `CurrentValue`, and `IsModified`.
- Tracked entities get change detection against a snapshot; only modified
  properties are written.
- For partial updates, `Attach` a stub and set `IsModified` per property.
- `State = Modified` marks every column and can overwrite fields with
  defaults — use it only when you truly have the full entity.
