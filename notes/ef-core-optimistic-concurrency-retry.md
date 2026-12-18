# EF Core Optimistic Concurrency and Retry

Optimistic concurrency assumes conflicts are rare: instead of locking a row
while editing, you check at save time that nobody changed it since you read
it. EF Core supports this with a concurrency token — most reliably a
`rowversion` column that SQL Server updates automatically on every write.

## Setting Up the Token

```csharp
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = null!;
}
```

EF Core includes the original `RowVersion` in the `WHERE` clause of the
`UPDATE`. If another transaction modified the row meanwhile, the version no
longer matches, zero rows are updated, and EF Core throws
`DbUpdateConcurrencyException`.

## Reload-and-Retry Loop

For changes that are safe to reapply (increment a counter, apply a discount
to the current price), catch the exception, reload the fresh values, reapply
the change, and save again — with a small retry cap so a hot row cannot loop
forever.

```csharp
const int maxAttempts = 3;
for (int attempt = 1; ; attempt++)
{
    var product = await db.Products.SingleAsync(p => p.Id == id, ct);
    product.Price *= 0.9m;   // 10% off the *current* price

    try
    {
        await db.SaveChangesAsync(ct);
        break;
    }
    catch (DbUpdateConcurrencyException) when (attempt < maxAttempts)
    {
        // Detach the stale entity so the next iteration reads fresh values
        db.Entry(product).State = EntityState.Detached;
        await Task.Delay(50 * attempt, ct);   // small backoff
    }
}
```

Reapplying the *intent* ("10% off current price") to fresh data is the key
idea — blindly resaving your stale values would silently overwrite the other
user's change, which is exactly what the token exists to prevent.

## Merge, Last-Writer-Wins, or Fail

When a conflict occurs there are three honest strategies:

- **Merge:** combine both changes field by field (you edited the name, they
  edited the price — keep both). Best UX, most code; EF Core exposes
  `OriginalValues`, `CurrentValues`, and `DatabaseValues` on the exception's
  entries to support it.
- **Last-writer-wins:** reload, overwrite with your values, save. Simple,
  but silently discards the other change — acceptable only for low-stakes
  fields.
- **Fail and inform:** surface the conflict to the user ("this record changed
  while you were editing; review and retry"). Right choice when overwriting
  would lose meaningful work, e.g. two editors on the same document.

## When Retrying Is Safe

Retry only when reapplying the operation to fresh state is still correct.
Relative updates (increment, percentage change) usually are; absolute writes
based on stale reads ("set balance to 500 because it was 600") are not —
those need a merge or a failure. Also cap attempts (2–3 is typical), add a
short backoff, and never retry inside a transaction that has other side
effects you cannot replay.

## Key Takeaways

- A `rowversion` concurrency token makes EF Core detect conflicting updates
  and throw `DbUpdateConcurrencyException`.
- Reload fresh values and reapply the intent; never resave stale values.
- Choose merge, last-writer-wins, or fail deliberately per use case.
- Cap retries with backoff, and only retry operations that stay correct when
  reapplied to newer data.
