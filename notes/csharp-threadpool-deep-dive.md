# ThreadPool Deep Dive in C#

## What the ThreadPool Is

The .NET ThreadPool is a pool of worker threads managed by the runtime. `Task.Run`, `Parallel.ForEach`, timers, and async continuations all queue work to it, so most managed code runs on ThreadPool threads without ever creating a `Thread` explicitly. The pool grows and shrinks its thread count automatically to match demand.

## Global vs Local Queues

The ThreadPool has one **global queue** and one **local queue per worker thread**. Work queued from outside the pool (for example `Task.Run` from the main thread) goes to the global queue. Work queued by a thread already running on the pool goes to that thread's local queue first, which keeps related work on the same thread and improves cache locality. This is the .NET implementation of the work-stealing scheduler described by the Task Parallel Library.

## Work Stealing

When a worker thread empties its own local queue, it does not sit idle: it first checks the global queue, then **steals** work from the tail of another thread's local queue. Stealing from the tail matters because the owner thread takes from the head, so the two rarely contend, and the stolen item is typically the oldest — often the largest chunk of work. This is how the pool balances load without a central dispatcher.

## Hill-Climbing Thread Injection

The pool does not add threads eagerly. A hill-climbing algorithm samples throughput as it adds threads: if adding a thread increases completed work per second, it keeps adding; if throughput flattens or drops, it backs off. New threads are injected slowly — roughly one new thread every 500 ms once the pool is above its minimum — so a sudden burst of blocking work can leave tasks queued for seconds while the pool ramps up.

## SetMinThreads and SetMaxThreads

`ThreadPool.SetMinThreads` raises the floor: the pool keeps at least that many threads ready, so a burst does not wait for slow injection. This is the correct fix for a known burst of blocking work at startup. `ThreadPool.SetMaxThreads` caps the ceiling, but lowering it is rarely a good idea — it can deadlock code that blocks waiting for pooled work.

```csharp
ThreadPool.GetMinThreads(out int workerMin, out int ioMin);
ThreadPool.SetMinThreads(workerMin: 32, completionPortThreads: 32);
```

The defaults are processor-count based (the worker minimum equals the number of logical processors). Check the current values before changing them, and prefer fixing blocking code over raising the minimum.

## Starvation Symptoms

ThreadPool starvation looks like this: CPU is low, yet requests time out and `Task.Run` work sits queued. It happens when pooled threads block synchronously — `Task.Result`, `.Wait()`, `Thread.Sleep`, or a blocking I/O call — so the pool has no free thread to run the continuation that would unblock them. The fix is to stop blocking: use `await` everywhere, use async I/O, and move genuinely long-running CPU work off the pool (see below). A quick diagnostic is the `ThreadPool Queue Length` counter or the `dotnet-counters` `threadpool-queue-length` metric: a queue that keeps growing while CPU stays low is starvation, not overload.

## Task.Run vs Task.Factory.StartNew(LongRunning)

`Task.Run` always queues work to the ThreadPool, which is right for short work. `Task.Factory.StartNew` with `TaskCreationOptions.LongRunning` is a hint that the work will run for a long time, so the scheduler creates a **dedicated thread** outside the pool instead of occupying a pooled thread:

```csharp
// Short work: use the pool.
await Task.Run(() => Compute());

// Long-running work: dedicated thread, keeps the pool free.
Task longTask = Task.Factory.StartNew(
    () => PollExternalQueue(cancellationToken),
    cancellationToken,
    TaskCreationOptions.LongRunning,
    TaskScheduler.Default);
```

Use `LongRunning` only for work that runs for seconds or indefinitely. Using it for short tasks wastes a thread per task. Also note that `Task.Factory.StartNew` without `TaskScheduler.Default` inherits the caller's scheduler, a classic source of UI-thread bugs — `Task.Run` does not have that trap.

## Key Takeaways

- Each worker thread has a local queue; idle threads steal from the tail of other threads' local queues, keeping load balanced.
- Thread injection is hill-climbing and slow (about one thread per 500 ms above the minimum), so bursts of blocking work can starve the pool.
- Raise `SetMinThreads` for known bursts; fix blocking code (`await` instead of `.Result`) rather than raising limits.
- Starvation shows as a growing queue with low CPU — a sign threads are blocked, not busy.
- `Task.Run` is for short pooled work; `TaskCreationOptions.LongRunning` gets a dedicated thread for long-running work.
