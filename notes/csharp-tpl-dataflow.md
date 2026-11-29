# TPL Dataflow

TPL Dataflow (`System.Threading.Tasks.Dataflow`) turns a pipeline into a network of blocks connected by links. Each block is an independent processing stage with its own input buffer, its own degree of parallelism, and built-in backpressure — you declare the shape of the pipeline and the library handles the threading, queuing, and completion.

## The Core Blocks

- **`BufferBlock<T>`** — a queue. Producers post messages; consumers receive them. The waiting room of a pipeline.
- **`TransformBlock<TInput, TOutput>`** — takes a message, applies a function, and passes the result downstream. The workhorse for map stages.
- **`ActionBlock<T>`** — the sink. Runs an action per message and produces nothing downstream. The final stage of most pipelines.
- **`TransformManyBlock<TInput, TOutput>`** — one input message fans out to many outputs (for example, splitting a file into lines).
- **`BatchBlock<T>`** — groups messages into batches of N, useful before a bulk database insert.

## Linking Blocks

`LinkTo` connects an output to an input, and `PropagateCompletion = true` forwards the completion signal so the whole pipeline shuts down when the source finishes:

```csharp
using System.Threading.Tasks.Dataflow;

var parse = new TransformBlock<string, int>(
    line => int.Parse(line),
    new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = 4 });

var square = new TransformBlock<int, int>(
    n => n * n,
    new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = 4 });

var print = new ActionBlock<int>(n => Console.WriteLine(n));

parse.LinkTo(square, new DataflowLinkOptions { PropagateCompletion = true });
square.LinkTo(print, new DataflowLinkOptions { PropagateCompletion = true });
```

## Worked Example: Read → Transform → Write

A pipeline that reads numbers from a file, doubles them, and writes the results — with completion propagation so `await print.Completion` waits for the entire pipeline to drain:

```csharp
var readLines = new TransformManyBlock<string, string>(
    path => File.ReadLines(path));

var doubleIt = new TransformBlock<string, int>(
    line => int.Parse(line) * 2,
    new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = Environment.ProcessorCount });

var write = new ActionBlock<int>(
    async n => await File.AppendAllTextAsync("out.txt", n + Environment.NewLine),
    new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = 1 }); // ordered writes

readLines.LinkTo(doubleIt, new DataflowLinkOptions { PropagateCompletion = true });
doubleIt.LinkTo(write, new DataflowLinkOptions { PropagateCompletion = true });

readLines.Post("numbers.txt");
readLines.Complete();
await write.Completion; // waits until every number is written
```

Numbers flow through in order until the parallel `doubleIt` stage: with `MaxDegreeOfParallelism > 1`, outputs may arrive out of order. If downstream order matters, set `EnsureOrdered = true` on the transform (the default) — it preserves output order at a small cost — or keep the final stage at parallelism 1, as above.

## Bounded Capacity and Backpressure

By default a block's input buffer is unbounded: a fast producer can flood memory with queued messages. `BoundedCapacity` caps the queue, and `Post` then returns `false` when full (use `SendAsync` to wait for space instead):

```csharp
var bounded = new TransformBlock<int, int>(
    n => n * 2,
    new ExecutionDataflowBlockOptions
    {
        BoundedCapacity = 100,
        MaxDegreeOfParallelism = 4
    });

foreach (var n in Enumerable.Range(0, 10_000))
    await bounded.SendAsync(n); // pauses when the queue is full — backpressure
bounded.Complete();
await bounded.Completion;
```

This is the difference between a pipeline that survives a burst and one that dies with an `OutOfMemoryException`: backpressure pushes the slowdown upstream to the producer instead of letting the queue grow without bound.

## Completion and Faults

`Complete()` tells a block no more messages are coming; its `Completion` task finishes when the buffered messages are processed. If a block's delegate throws, the block faults: its `Completion` task faults, it stops accepting messages, and — with `PropagateCompletion` — the fault flows downstream. Always `await` the final block's `Completion` inside a `try/catch`, or a faulted pipeline fails silently.

## Dataflow vs Channels

Both build pipelines, and the choice is about shape:

| | TPL Dataflow | Channels |
|---|---|---|
| Best for | Multi-stage pipelines with different parallelism per stage | Simple producer/consumer queues, manual loops |
| Backpressure | `BoundedCapacity` + `SendAsync` | `BoundedChannelOptions` |
| Composition | Blocks link declaratively | You write the reader/writer loops yourself |
| Dependency | NuGet package `System.Threading.Tasks.Dataflow` | Built into .NET (`System.Threading.Channels`) |

Pick Dataflow when the pipeline has several stages with different parallelism needs; pick Channels when a single queue plus a `while (await reader.WaitToReadAsync())` loop is all you need.

## Key Takeaways

- TPL Dataflow models a pipeline as linked blocks: `BufferBlock` queues, `TransformBlock` maps, `ActionBlock` sinks.
- `LinkTo` with `PropagateCompletion = true` wires shutdown through the pipeline; awaiting the last block's `Completion` waits for everything to drain.
- `MaxDegreeOfParallelism` controls per-stage concurrency; `EnsureOrdered` preserves order through parallel stages.
- `BoundedCapacity` plus `SendAsync` gives real backpressure — a fast producer waits instead of flooding memory.
- Use Dataflow for multi-stage pipelines with per-stage parallelism; use Channels for a single simple queue.
