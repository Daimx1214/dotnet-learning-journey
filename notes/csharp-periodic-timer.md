# PeriodicTimer in C#

`System.Threading.PeriodicTimer` (.NET 6+) is the modern way to run work
on a repeating interval in async code. Unlike `System.Threading.Timer`,
it does not use callbacks: you `await` each tick, so the loop body runs
on your own async flow and backpressure is natural.

## Basic usage

```csharp
using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));

while (await timer.WaitForNextTickAsync())
{
    Console.WriteLine($"Tick at {DateTimeOffset.Now:T}");
    await DoWorkAsync();
}
```

`WaitForNextTickAsync` returns `true` when a tick fires and `false`
when the timer is disposed, which ends the loop cleanly.

## Cancellation

Pass a `CancellationToken` so shutdown is prompt instead of waiting for
the next interval:

```csharp
using var cts = new CancellationTokenSource();

try
{
    while (await timer.WaitForNextTickAsync(cts.Token))
    {
        await PollQueueAsync(cts.Token);
    }
}
catch (OperationCanceledException)
{
    // Normal shutdown path.
}
```

Note the difference: disposal makes the await return `false`, while
cancellation throws `OperationCanceledException`.

## Tick coalescing (the important behaviour)

If the loop body takes longer than the period, ticks do **not** pile up.
`PeriodicTimer` coalesces missed ticks into a single pending tick:

- Period 1s, body takes 3.5s: the next `WaitForNextTickAsync` returns
  immediately once, not three times.
- After that, the schedule continues; there is no catch-up burst.

This is usually what you want for polling, health checks, and cache
refresh: stale ticks have no value.

## Worked example

Period = 2s. Body durations: 0.5s, 5s, 0.5s.

| Tick | Fires at | Body ends | Next wait |
|------|----------|-----------|-----------|
| 1    | t=2.0    | t=2.5     | waits until t=4.0 |
| 2    | t=4.0    | t=9.0     | returns immediately (ticks at 6, 8 coalesced) |
| 3    | t=9.0    | t=9.5     | waits until t=10.0 |

So three body runs happen by t=10 even though five periods elapsed.

## In a BackgroundService

```csharp
protected override async Task ExecuteAsync(CancellationToken stoppingToken)
{
    using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
    while (await timer.WaitForNextTickAsync(stoppingToken))
    {
        await CleanupExpiredSessionsAsync(stoppingToken);
    }
}
```

The first tick fires after one full period, not immediately. If you
need an immediate first run, use a `do { ... } while (...)` shape or
call the work once before entering the loop.

## Pitfalls

- Only **one** consumer may call `WaitForNextTickAsync` at a time;
  concurrent waits throw `InvalidOperationException`.
- The period must be positive (or `Timeout.InfiniteTimeSpan` to disable
  ticking); zero or negative values throw.
- Forgetting `using`/disposal leaks the underlying timer.
- It is not a precision scheduler: ticks can be delayed by thread-pool
  pressure, so never use it for hard real-time deadlines.
- Exceptions in the body kill the loop unless you catch them inside.

## Key Takeaways

- `PeriodicTimer` replaces callback timers with a clean `await` loop.
- Missed ticks coalesce into one; there is no catch-up burst.
- Disposal ends the loop with `false`; cancellation throws.
- Ideal for polling and periodic maintenance in hosted services.
