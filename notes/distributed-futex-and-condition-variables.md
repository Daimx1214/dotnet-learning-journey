# Futexes and Condition Variables

When threads need to wait for something — data in a queue, a free slot in a buffer — spinning wastes CPU and naive sleeping risks missed wakeups. The operating system primitive that solves this efficiently on Linux is the futex, and the programming abstraction built on top of it is the condition variable. Understanding both explains how locks and queues work underneath managed runtimes like .NET.

## The Futex Idea

A futex (fast userspace mutex) is a word of memory in userspace plus two
kernel operations:

- `FUTEX_WAIT(address, expected)`: atomically check that the word at
  `address` still equals `expected`; if so, sleep. If the value has already
  changed, return immediately instead of sleeping.
- `FUTEX_WAKE(address, count)`: wake up to `count` threads sleeping on
  that address.

The atomic check-then-sleep is the whole trick. A lock implementation keeps its state in the futex word and only enters the kernel when there is actual contention:

```text
lock(word):
    if atomic_compare_exchange(word, 0, 1) succeeds:
        return                      # uncontended: no syscall at all
    while atomic_exchange(word, 2) != 0:
        futex_wait(word, 2)         # sleep until woken
```

Uncontended locking is a single atomic instruction in userspace — no system call, no context switch. The kernel is involved only to park and wake threads that genuinely have to wait.

## Condition Variables: Wait, Signal, Broadcast

A condition variable lets a thread wait until some predicate over shared
state becomes true, while releasing the associated mutex during the wait.
The three operations are:

- **Wait:** atomically release the mutex and sleep; reacquire the mutex
  before returning.
- **Signal:** wake one waiting thread (if any).
- **Broadcast:** wake all waiting threads.

The canonical bounded-buffer consumer looks like this in pseudocode:

```text
lock(mutex)
while queue is empty:          # while, not if!
    cond_wait(notEmpty, mutex) # releases mutex while sleeping
item = queue.pop()
cond_signal(notFull)
unlock(mutex)
```

## Spurious Wakeups

The `while` loop is not optional. Condition variables may wake a thread
**spuriously** — without any signal — and even with a real signal, another
thread may grab the item first, so the predicate can be false again by the
time the waiter reacquires the mutex. Correct code always rechecks the
predicate in a loop after every wakeup. This design is deliberate: it lets
implementations (including futex-based ones) be simpler and faster, at the
cost of requiring the loop idiom.

## Mesa vs Hoare Semantics

Two classic semantics describe what signal does:

- **Hoare semantics:** the signaler immediately hands the mutex and CPU to
  the woken waiter, which runs before the signaler continues. The predicate
  is guaranteed true when the waiter resumes. Elegant, but expensive to
  implement because of the forced context switches.
- **Mesa semantics:** signal is merely a hint — the woken thread is made
  runnable and competes for the mutex like everyone else. The predicate may
  no longer hold, hence the mandatory `while` loop.

POSIX condition variables, Java monitors, and .NET all use Mesa semantics.
When you read "signal and continue" versus "signal and wait" in textbooks,
that is this distinction.

## Relation to .NET: Monitor.Wait and Pulse

.NET exposes condition variables through `Monitor.Wait`, `Monitor.Pulse`,
and `Monitor.PulseAll`, used inside a `lock` block:

```csharp
lock (_gate)
{
    while (_queue.Count == 0)
        Monitor.Wait(_gate);   // releases _gate, sleeps, reacquires
    item = _queue.Dequeue();
    Monitor.Pulse(_gate);      // wake one waiter
}
```

`Pulse` is signal, `PulseAll` is broadcast. In modern code you usually
reach for higher-level tools instead — `BlockingCollection<T>`,
`Channel<T>`, `SemaphoreSlim`, or `async`/`await` — which are built on the
same ideas without blocking a thread. But the wait/pulse model still
underpins them conceptually, and on Linux the runtime's low-level
synchronization ultimately rests on futexes.

## Key Takeaways

- A futex combines a userspace atomic word with kernel wait/wake; the
  uncontended path never makes a syscall.
- Condition variables provide wait/signal/broadcast tied to a mutex, which
  is released while waiting and reacquired before returning.
- Always wait in a `while` loop: spurious wakeups and competing threads
  mean the predicate must be rechecked.
- POSIX, Java, and .NET use Mesa ("signal and continue") semantics, not
  Hoare's immediate handoff.
- `Monitor.Wait`/`Pulse`/`PulseAll` are .NET's condition variables; prefer
  `Channel<T>` and friends in new code.
