# EF Core Execution Strategies and Retry on Failure

Cloud databases fail transiently: a failover, a throttling event, or a
dropped connection can abort a query that would succeed a second later.
EF Core's execution strategy is the built-in mechanism for retrying such
operations safely instead of surfacing every blip to the user.

## Enabling retry on failure

For SQL Server, retry is configured on the provider options:

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
        sql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null)));
```

- `maxRetryCount` is how many times a failed operation is retried
  (default 6 retries in the built-in strategy when using the parameterless
  overload).
- `maxRetryDelay` caps the delay between attempts; the actual delay uses
  exponential backoff with jitter, so retries do not hammer the database
  in lockstep.
- `errorNumbersToAdd` adds provider error numbers to the list treated as
  transient, for example a custom error your stored procedures raise when
  they detect a retryable condition.

Only transient errors are retried; constraint violations and other
deterministic failures surface immediately, since retrying fails identically.

## What gets retried

EF Core wraps each operation it executes (queries, `SaveChanges`,
migrations) in the strategy; on a transient fault the whole operation
is re-executed from the start after a delay, up to the retry limit.

## User-initiated transactions

The important exception: if you open a transaction yourself with
`BeginTransaction`, EF Core cannot simply retry individual commands,
because the transaction state would be ambiguous after a failure. With a
retrying strategy configured, code like this throws at runtime:

```csharp
// Throws: user-initiated transactions are not supported
// with a retrying execution strategy unless wrapped.
await using var tx = await context.Database.BeginTransactionAsync();
context.Orders.Add(order);
await context.SaveChangesAsync();
await tx.CommitAsync();
```

The fix is to run the entire unit of work inside the strategy, so the
whole transaction is retried as one piece:

```csharp
var strategy = context.Database.CreateExecutionStrategy();

await strategy.ExecuteAsync(async () =>
{
    await using var tx = await context.Database.BeginTransactionAsync();

    context.Orders.Add(order);
    await context.SaveChangesAsync();

    await tx.CommitAsync();
});
```

Everything inside the delegate must be safe to run more than once,
because a transient failure after `SaveChanges` but before `Commit`
re-runs the delegate from the top.

## Idempotency warning

Retrying re-executes your code, so side effects outside the transaction
are the danger:

- Sending an email, charging a card, or publishing a message inside the
  retried delegate can happen twice if the first attempt failed after
  that step. Move such effects after the strategy completes, or make
  them idempotent with a deduplication key.
- Adding entities to the context inside the delegate is fine only if the
  delegate creates them fresh each attempt; re-adding the same tracked
  entity on retry can cause duplicate-key or tracking errors. Use a new
  `DbContext` per attempt, or clear the change tracker between attempts.
- Non-transactional database writes (for example raw SQL executed outside
  the transaction) are not rolled back, so a retry can duplicate them.

## Pitfalls

- **Retrying non-transient logic errors**: if everything is failing,
  retries only add latency. Keep `maxRetryCount` modest.
- **Long transactions**: a retried long transaction multiplies lock hold
  time; keep transactional units small.
- **Assuming retry means success**: after the limit, the original
  exception still propagates; handle it at the boundary.

## Key Takeaways

- `EnableRetryOnFailure` retries transient faults with backoff; tune
  count, max delay, and extra error numbers as needed.
- User-initiated transactions must run inside
  `strategy.ExecuteAsync(...)` so the whole unit retries together.
- Anything inside the retried delegate must be idempotent, especially
  side effects outside the database transaction.
