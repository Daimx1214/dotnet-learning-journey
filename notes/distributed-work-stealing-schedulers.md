# Work-Stealing Schedulers

A work-stealing scheduler runs many small tasks on a fixed pool of threads
without a central bottleneck. Each thread owns a double-ended queue
(deque) of pending tasks. A thread works on its own tasks; when it runs
out, it *steals* tasks from another thread's deque. This is the design
behind Java's ForkJoinPool, .NET's ThreadPool, Go's goroutine scheduler
(in spirit), and Rayon in Rust.

## Per-Thread Deques, Opposite Ends

The trick is which end each side uses:

- The **owner** thread pushes and pops from the **bottom** (tail) of its
  own deque — LIFO order, so it runs the most recently created task next.
  That task's data is likely still in cache, and depth-first execution
  keeps memory use bounded.
- A **stealing** thread takes from the **top** (head) — the oldest task,
  which is typically the largest chunk of remaining work. Stealing one big
  chunk amortises the steal cost, and the thief then subdivides it locally.

```text
        steal from top                owner pushes/pops bottom
             │                                    │
             ▼                                    ▼
   deque: [ oldest ............ newest ]
```

Because owner and thieves usually touch opposite ends, contention is rare.
Only when the deque has exactly one item do they collide, and a single
atomic compare-and-swap decides who gets it.

## Why Not One Central Queue?

A single shared queue with a lock is simpler, but every push and pop
contends on that lock and bounces the queue's cache line between cores.
At millions of tiny tasks per second, the queue itself becomes the
bottleneck. Work stealing removes the central lock from the hot path: the
common case (owner pushing/popping its own deque) needs no lock at all in
classic Chase–Lev deque designs, and stealing is the rare, slower path.

It also balances load automatically. Busy threads accumulate work in their
deques; idle threads steal it. No coordinator decides assignments, and
irregular workloads — where some branches of a computation explode and
others finish instantly — even out on their own.

## Fork-Join: The Natural Workload

Work stealing shines with recursive divide-and-conquer: a task splits its
input, forks subtasks, and joins the results (parallel quicksort, tree
traversal, matrix operations). The owner dives depth-first down one branch
while thieves pick up the large sibling subtrees left near the top of its
deque.

```csharp
// .NET: Task.Run queues to the ThreadPool, which work-steals.
var left  = Task.Run(() => Sum(data, 0, mid));
var right = Task.Run(() => Sum(data, mid, data.Length));
long total = await left + await right;
```

## .NET ThreadPool Details

The .NET ThreadPool keeps a global queue plus a **local work-stealing
queue per thread**. `Task.Run` from a thread-pool thread usually enqueues
locally; other threads steal from it when idle, and the global queue is
checked periodically for fairness so externally queued work is not starved.
This is why fine-grained `Task.Run` fan-out scales well, while blocking a
pool thread (`Task.Wait`, synchronous I/O) hurts: a blocked thread cannot
steal, and the pool must slowly inject replacement threads.

## Key Takeaways

- Each thread owns a deque; owners use the bottom (LIFO, cache-friendly),
  thieves steal the oldest, largest task from the top.
- No central lock on the hot path means millions of small tasks per second
  are feasible.
- Load balancing is emergent: idle threads steal from busy ones, handling
  irregular fork-join workloads.
- .NET's ThreadPool uses per-thread local queues plus a global queue;
  blocking pool threads defeats the mechanism.
- Work stealing suits many small CPU tasks; for blocking I/O, async/await
  is the right tool instead.
