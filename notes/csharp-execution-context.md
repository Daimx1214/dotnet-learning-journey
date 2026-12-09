# ExecutionContext in C#

`ExecutionContext` is the ambient state that flows with an asynchronous operation: security context, culture, and — most importantly for application code — `AsyncLocal<T>` values. When you `await` something, the runtime captures the current `ExecutionContext` and restores it on the continuation, so your logical call context survives thread switches.

## Why Context Flows Across Awaits

An `async` method may resume on a different thread-pool thread after an `await`. Without context flow, anything stored in thread-local or ambient state would be lost or, worse, belong to a different operation. `ExecutionContext` solves this by capturing the context at the `await` and re-applying it when the continuation runs:

```csharp
var currentUser = new AsyncLocal<string?>();

async Task HandleRequestAsync(string user)
{
    currentUser.Value = user;          // Set on thread A.
    await Task.Delay(100);             // Continuation may run on thread B...
    Console.WriteLine(currentUser.Value); // ...but still prints the same user.
}
```

The value follows the *logical* operation, not the thread. That is the whole point: `AsyncLocal<T>` is backed by `ExecutionContext`, and the runtime carries it for you automatically.

## AsyncLocal<T> and Change Notifications

`AsyncLocal<T>` is the public face of `ExecutionContext` flow. Each async operation gets its own copy-on-write view: a child operation can change the value without affecting its parent, because the value is copied when the context is captured, not shared by reference.

```csharp
var correlationId = new AsyncLocal<string?>(OnValueChanged);

static void OnValueChanged(AsyncLocalValueChangedArgs<string?> args)
{
    Console.WriteLine($"Changed from {args.PreviousValue} to {args.CurrentValue} " +
                      $"(thread changed: {args.ThreadContextChanged})");
}

async Task ParentAsync()
{
    correlationId.Value = "req-1";
    await ChildAsync();          // Child sees "req-1".
    Console.WriteLine(correlationId.Value); // Still "req-1" here.
}

async Task ChildAsync()
{
    correlationId.Value = "req-2"; // Only affects this branch.
    await Task.Delay(10);
}
```

The `ThreadContextChanged` flag tells you whether the value changed because the execution context moved to another thread — a hint that the change is a context restore, not a real assignment.

## ExecutionContext.SuppressFlow

Capturing the context on every `await` and every `Task.Run` has a cost, and sometimes you deliberately do not want the context to flow — for example when starting a fire-and-forget background task that must not inherit the request's user, culture, or correlation ID. `ExecutionContext.SuppressFlow()` stops the capture:

```csharp
using (ExecutionContext.SuppressFlow())
{
    // This task starts with a clean context: no AsyncLocal values,
    // no caller identity, no culture from the current request.
    _ = Task.Run(() => BackgroundCleanupAsync());
}
```

`SuppressFlow()` returns an `AsyncFlowControl` struct that you must dispose (or `using`) to restore flow. Forgetting to restore it leaves flow suppressed for the rest of the current context, which silently breaks `AsyncLocal<T>` values downstream — a bug that is hard to trace because nothing throws.

A common real-world use is inside libraries that queue work to the thread pool: suppressing flow avoids leaking the caller's context into long-lived background work and avoids the capture cost on hot paths.

## The Cost of Capturing Context

Every `await`, `Task.Run`, `ThreadPool.QueueUserWorkItem`, and timer callback captures the current `ExecutionContext` (unless flow is suppressed). The capture is a copy of the context's state — cheap when the context is empty, but it grows with the number of `AsyncLocal<T>` values in play. Two practical consequences:

- **Do not store large objects in `AsyncLocal<T>`.** A big object graph gets copied into every continuation, every queued work item, and every child task. Store a small ID or a reference to a shared, immutable object instead.
- **Do not set `AsyncLocal<T>` values in tight loops.** Each assignment triggers a copy-on-write of the context. Setting the value once per request is fine; setting it per iteration of a hot loop is not.

`ExecutionContext` itself is immutable: every change produces a new instance. That immutability is what makes the copy-on-write semantics safe, but it is also why the cost is proportional to how much context you carry.

## ExecutionContext.Run

`ExecutionContext.Run` executes a delegate under a captured context — this is what the runtime does internally for continuations, and you can use it directly when you capture a context in one place and need to run code under it elsewhere:

```csharp
ExecutionContext? captured = ExecutionContext.Capture();

ThreadPool.QueueUserWorkItem(_ =>
{
    // Restore the caller's context on this thread-pool thread.
    ExecutionContext.Run(captured!, state =>
    {
        Console.WriteLine($"Correlation ID: {correlationId.Value}");
    }, null);
});
```

`Capture()` returns `null` when there is nothing to flow (no `AsyncLocal<T>` values set), so check for `null` before calling `Run`. In practice you rarely need `ExecutionContext.Run` directly — `await` and `Task.Run` do it for you — but it is the primitive that makes `AsyncLocal<T>` work, and understanding it explains why context flow has a cost and why `SuppressFlow` exists.

## ExecutionContext vs SynchronizationContext

The two are often confused but do different jobs:

| Concept | Job |
| --- | --- |
| `ExecutionContext` | Carries ambient state (`AsyncLocal<T>`, culture, identity) across awaits |
| `SynchronizationContext` | Decides *where* a continuation runs (UI thread, request context, thread pool) |

`ExecutionContext` answers "what ambient state does this operation see?"; `SynchronizationContext` answers "which thread runs the continuation?". `ConfigureAwait(false)` affects the latter, not the former — context still flows even with `ConfigureAwait(false)`.

## Key Takeaways

- `ExecutionContext` captures ambient state at each `await` and restores it on the continuation, so `AsyncLocal<T>` values follow the logical operation across thread switches.
- Changes to an `AsyncLocal<T>` in a child operation do not leak back to the parent, thanks to copy-on-write semantics.
- `ExecutionContext.SuppressFlow()` stops context capture for background work that must not inherit the caller's state — always restore it with `using`.
- Capturing context has a cost proportional to what you carry: keep `AsyncLocal<T>` values small and set them once per operation, not per iteration.
- `ExecutionContext` carries *what* an operation sees; `SynchronizationContext` decides *where* it runs — `ConfigureAwait(false)` only affects the latter.
