# System.Threading.Barrier in C#

A `Barrier` makes a fixed group of threads wait for each other at the
end of each phase, then releases them all together to start the next
phase. It is the tool for algorithms that run in lockstep rounds —
parallel simulations, multi-phase computations, or test harnesses that
need every worker to reach the same point before anyone continues.

## Phases and the participant count

A barrier is created with the number of participants. Each participant
calls `SignalAndWait` when it finishes its work for the current phase;
when the last participant signals, the barrier opens and the next phase
begins. `CurrentPhaseNumber` counts phases starting from 0.

```csharp
const int workers = 4;
using var barrier = new Barrier(workers);

var tasks = Enumerable.Range(0, workers).Select(workerId => Task.Run(() =>
{
    for (int phase = 0; phase < 3; phase++)
    {
        Console.WriteLine($"Worker {workerId} doing phase {phase}");
        Thread.Sleep(100 * (workerId + 1)); // workers finish at different times

        barrier.SignalAndWait(); // wait until all 4 workers arrive

        Console.WriteLine($"Worker {workerId} starting phase {phase + 1}");
    }
})).ToArray();

await Task.WhenAll(tasks);
```

No worker starts phase 1 until every worker has finished phase 0, even
though worker 0 finished its phase-0 work long before worker 3. Without
the barrier, a fast worker would read data the slow worker had not
written yet.

## The post-phase action

The constructor accepts an optional post-phase action that runs once per
phase, after the last participant signals and before anyone is released:

```csharp
int round = 0;
using var barrier = new Barrier(3, _ =>
{
    // Runs once per phase, on the thread of the last arriver.
    Interlocked.Increment(ref round);
    Console.WriteLine($"Round {round} complete — merging partial results.");
});
```

Use it to merge partial results, swap buffers, or log progress between
phases. Keep it short: every participant is waiting for it to return.
It runs on the last arriving thread, so do not assume which thread that
is, and do not call `SignalAndWait` from inside it.

## Dynamic participants

The participant count is not fixed forever. `AddParticipant` and
`RemoveParticipant` change it between phases:

```csharp
using var barrier = new Barrier(2);

// A third worker joins after the first phase:
barrier.AddParticipant();
```

`RemoveParticipant` lets a worker leave the group permanently instead of
waiting at the next barrier — a clean way to shut down one worker while
the others continue. Both methods throw if called while a phase is in
flight in a way that would corrupt the count, so change the count only
between phases, and a participant that wants to leave should call
`RemoveParticipant` instead of `SignalAndWait`.

## A parallel-phase example: summing in rounds

```csharp
const int workers = 4;
const int rounds = 3;
int[] partial = new int[workers];
int total = 0;

using var barrier = new Barrier(workers, _ =>
{
    total = partial.Sum(); // merge once, after all workers reported
});

var tasks = Enumerable.Range(0, workers).Select(id => Task.Run(() =>
{
    var random = new Random(id);
    for (int round = 0; round < rounds; round++)
    {
        partial[id] = random.Next(1, 100); // each worker's round result
        barrier.SignalAndWait();            // wait for all, then total is ready
        Console.WriteLine($"Round {round}: worker {id} sees total {total}");
    }
})).ToArray();

await Task.WhenAll(tasks);
```

Each round, every worker writes its partial result, the barrier fires the
post-phase action to compute the total, and only then does any worker
read it. Without the barrier, a worker could read `total` before the
others had written their parts.

## Key Takeaways

- `Barrier` releases all participants together at the end of each phase; nobody starts the next phase early.
- Create it with the participant count; each participant calls `SignalAndWait` once per phase.
- The post-phase action runs once per phase, after the last arrival — use it to merge results between rounds.
- `AddParticipant` / `RemoveParticipant` change the group size between phases for dynamic workloads.
- Keep phases short and the post-phase action shorter; a barrier that one thread never reaches blocks everyone forever.
