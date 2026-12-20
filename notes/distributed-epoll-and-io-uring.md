# epoll vs io_uring

High-performance Linux servers must watch thousands of sockets without a
thread per connection. `epoll` has been the standard answer since 2002;
`io_uring` (kernel 5.1, 2019) is the newer design. The core difference is
the model: epoll is **readiness-based**, io_uring is **completion-based**.

## Readiness vs Completion

With epoll, the kernel tells you a socket is *ready* — readable or
writable — and then your code performs the actual `read`/`write` syscall
itself. This is the **reactor** pattern: react to readiness by doing the I/O.

With io_uring, you hand the kernel a description of the operation ("read
up to 4 KB from fd 7 into this buffer") and the kernel performs it,
notifying you when it is *complete*, with the result already in your
buffer. This is the **proactor** pattern, similar in spirit to Windows
IOCP (I/O completion ports).

| Aspect | epoll (reactor) | io_uring (proactor) |
|--------|-----------------|---------------------|
| Kernel reports | Readiness | Completion + result |
| Who calls read/write | Your code, after the event | Kernel, from your request |
| Syscalls per operation | `epoll_wait` + `read`/`write` | Batched; can be near zero |
| Scope | Sockets/pipes (pollable fds) | Files, sockets, timers, many op types |

## How io_uring Works

io_uring uses two ring buffers shared between user space and the kernel:

- **Submission Queue (SQ):** your code writes request entries (SQEs) —
  opcode, fd, buffer, offset — then optionally calls `io_uring_enter` to
  tell the kernel. Many requests can be submitted with one syscall, or
  with a kernel polling thread, none at all.
- **Completion Queue (CQ):** the kernel writes result entries (CQEs) with
  the byte count or error. Your code harvests them from shared memory
  without a syscall in the common case.

Because submission and completion are just memory writes to shared rings,
io_uring amortises syscall overhead across batches and avoids copying
through intermediate buffers. Registered (pre-pinned) buffers and files
cut per-operation setup further. The trade-offs are complexity, a large
API surface, and historically some security-driven restrictions in
containers.

## Where .NET Fits

.NET's async socket I/O on Linux is built on epoll under the hood: the
runtime's socket engine waits for readiness and then issues the actual
receive/send, completing the `Task` (or the `SocketAsyncEventArgs`
callback) afterwards. `SocketAsyncEventArgs` exists to let high-throughput
servers reuse buffers and event-args objects instead of allocating per
operation, which matters at tens of thousands of messages per second.
On Windows the same APIs sit on IOCP, a true completion model — one reason
the async API shape (`Task`-based completion) maps naturally to both.

For most applications this distinction is invisible: `await socket.ReceiveAsync(...)`
is the right level. It matters when building proxies, databases, or
network frameworks, where syscall count and buffer copies dominate CPU.

## Key Takeaways

- epoll = readiness (reactor): kernel says "ready", you do the I/O.
- io_uring = completion (proactor): kernel does the I/O and reports the
  result, like Windows IOCP.
- Shared submission/completion rings let io_uring batch work and avoid
  syscalls in the hot path.
- .NET async sockets use epoll on Linux and IOCP on Windows;
  `SocketAsyncEventArgs` reduces allocations for high-throughput servers.
- Reach for these details only when profiling shows syscall/copy overhead;
  plain async/await is right for most code.
