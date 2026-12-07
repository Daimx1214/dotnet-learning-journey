# Idempotency in ASP.NET Core APIs

An operation is **idempotent** when repeating it has the same
effect as doing it once. `GET`, `PUT` and `DELETE` are idempotent
by definition in HTTP; `POST` is not. The problem: clients retry
`POST` requests — a timeout, a dropped connection, a load
balancer retry — and without protection the server executes the
same payment or order twice. An **idempotency key** fixes this.

## The Idempotency-Key Flow

1. The client generates a unique key (a GUID) per logical
   operation and sends it in an `Idempotency-Key` header.
2. The server checks a store (database table or cache) for the
   key. If it is absent, it executes the operation, stores the key
   **together with the response**, and returns the response.
3. If the key is already present, the server does **not** re-run
   the operation — it returns the stored response, with the same
   status code and body.

The key insight is that the key and the response must be stored
atomically with the operation itself (same database transaction),
otherwise a crash between "execute" and "store" still allows a
duplicate.

```csharp
// Minimal idempotency filter for a POST endpoint.
// Assumes a table IdempotencyKeys(Key PK, ResponseJson, StatusCode).
app.MapPost("/orders", async (OrderRequest req, HttpContext ctx, AppDb db) =>
{
    string key = ctx.Request.Headers["Idempotency-Key"].FirstOrDefault()
        ?? throw new BadHttpRequestException("Idempotency-Key header is required.");

    var existing = await db.IdempotencyKeys.FindAsync(key);
    if (existing is not null)
    {
        // Replay: same response, no re-execution.
        ctx.Response.StatusCode = existing.StatusCode;
        return Results.Content(existing.ResponseJson, "application/json");
    }

    // Execute inside a transaction so the key and the order land together.
    await using var tx = await db.Database.BeginTransactionAsync();
    var order = new Order { Total = req.Total };
    db.Orders.Add(order);
    await db.SaveChangesAsync();

    string body = JsonSerializer.Serialize(new { order.Id, order.Total });
    db.IdempotencyKeys.Add(new IdempotencyKey
    {
        Key = key, ResponseJson = body, StatusCode = 201
    });
    await db.SaveChangesAsync();
    await tx.CommitAsync();

    return Results.Created($"/orders/{order.Id}", new { order.Id, order.Total });
});
```

## Replay vs Conflict: 200 vs 409

Two different replays need different answers:

- **Same key, same request body** — a genuine retry. Return the
  stored response (e.g. `201 Created` with the original order).
  The client cannot tell it was a replay, and that is the point.
- **Same key, different request body** — the client reused a key
  for a different operation. That is a client bug, so return
  `409 Conflict` (or `422`). Store a hash of the request body
  alongside the key to detect this.

## When NOT to Use Idempotency Keys

- `GET` requests: they are already safe and idempotent, and a key
  adds nothing but a cache lookup.
- Operations that are *meant* to happen every time, like
  appending an audit-log event or incrementing a counter — a
  replayed key would wrongly suppress a legitimate second event.
- Retries on genuinely non-idempotent operations where the
  operation itself cannot be made safe: the key only helps if the
  server checks it *before* executing. If a third-party call
  inside the handler has no key support, the retry can still
  double-charge downstream.

## Practical Details

- **Key lifetime:** expire keys after a sensible window (e.g. 24
  hours). Keeping them forever grows the table; expiring them too
  soon re-opens the duplicate window. Pick the window from the
  client's retry behaviour, not from a guess.
- **Uniqueness:** the key must be unique per logical operation,
  not per HTTP attempt. The client generates one key and reuses it
  across its retries of the same operation.
- **Concurrency:** two identical requests arriving at the same
  instant must not both pass the "key absent" check. The unique
  constraint on the key column (plus handling the violation) is
  the real guard, not an `if` check.
- **Scope the key to the operation and the user:** a key from
  user A must never replay user B's response. Include the user or
  account in the lookup.

## Key Takeaways

- An idempotency key lets a client safely retry a `POST`: the
  server executes once and replays the stored response afterwards.
- Store the key and the response atomically with the operation,
  in the same transaction, or a crash still allows duplicates.
- Same key + same body replays the stored response; same key +
  different body is a client bug and deserves a `409 Conflict`.
- Do not use keys on `GET` (already idempotent) or on operations
  that must run every time, like audit events.
- The unique constraint on the key column is the real concurrency
  guard; also scope keys per user and expire them after a chosen
  window (e.g. 24 hours).
