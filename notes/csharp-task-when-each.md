# Task.WhenEach in .NET 9

`Task.WhenAll` waits for everything and hands you all results at once, so one slow operation delays processing of the fast ones. .NET 9 adds `Task.WhenEach`, which returns an `IAsyncEnumerable<Task<T>>` that yields each task as it completes, letting you process results in completion order.

## Basic Usage

```csharp
var tasks = urls.Select(url => httpClient.GetStringAsync(url)).ToList();

await foreach (var completed in Task.WhenEach(tasks))
{
    string html = await completed; // already finished, will not block
    Console.WriteLine($"Got {html.Length} chars");
}
```

Each yielded task is already completed (successfully, faulted, or cancelled), so awaiting it inside the loop returns immediately or throws that task's exception. There is also a non-generic overload for `Task` (no result).

## Versus WhenAll and WhenAny Loops

- `WhenAll`: simplest when you need every result before continuing; results come back in input order, and the first exception surfaces only after all tasks finish (the rest are in the inner exceptions).
- `WhenAny` in a loop: the old way to get completion order, but it is O(n^2) because each iteration rescans the remaining tasks, and it is easy to get wrong (forgetting to remove the completed task loops forever).
- `WhenEach`: completion order with clean `await foreach` syntax and an efficient internal implementation.

```csharp
// The old pattern WhenEach replaces:
var remaining = tasks.ToList();
while (remaining.Count > 0)
{
    var done = await Task.WhenAny(remaining);
    remaining.Remove(done);
    Process(await done);
}
```

## Exception Handling

Exceptions are observed per task, when you await that yielded task — not aggregated at the end. If you want one failure to not stop the rest, catch inside the loop:

```csharp
await foreach (var completed in Task.WhenEach(tasks))
{
    try
    {
        var result = await completed;
        Process(result);
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"One request failed: {ex.Message}");
    }
}
```

If an exception escapes the loop, the remaining tasks keep running in the background; their exceptions become unobserved unless you keep references and await them. Decide deliberately: either catch per task, or accept abandoning the rest (and consider passing a `CancellationToken` into the operations so you can stop them).

## Ordering and Identity

Yield order is completion order, not input order. If you need to know which input a result belongs to, carry an identifier with the task:

```csharp
var tasks = urls.Select(async url => (Url: url, Html: await Fetch(url)));

await foreach (var completed in Task.WhenEach(tasks))
{
    var (url, html) = await completed;
    Console.WriteLine($"{url}: {html.Length} chars");
}
```

Tasks that complete at nearly the same time may yield in either order; do not depend on tie-breaking. Already-completed tasks in the input are yielded promptly, still in completion order as far as it can be determined.

## Pitfalls

- `WhenEach` does not start the tasks; like `WhenAll`, it only observes tasks you already created. Passing `urls.Select(...)` without materialising can create tasks lazily — call `ToList()` first so all operations start.
- Breaking out of the loop early does not cancel the remaining tasks.
- It is .NET 9+ only; for older targets, use the `WhenAny` loop or a channel.
- Unbounded fan-out is still your problem: combine with `SemaphoreSlim` if creating thousands of tasks would overwhelm a downstream service.

## Key Takeaways

- `Task.WhenEach` yields tasks in completion order as `IAsyncEnumerable`.
- Awaiting each yielded task is immediate; exceptions surface per task.
- It replaces the error-prone, O(n^2) `WhenAny`-in-a-loop pattern.
- Completion order is not input order — tag results with an ID if needed.
- Materialise the task list first, and handle abandonment/cancellation explicitly.
