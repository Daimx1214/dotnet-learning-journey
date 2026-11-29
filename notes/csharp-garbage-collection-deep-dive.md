# C# Garbage Collection Deep Dive

The .NET garbage collector (GC) is a generational, tracing collector. It reclaims memory by finding objects that are no longer reachable from any root (statics, stack locals, CPU registers, pinned handles) and freeing the rest. You rarely need to think about it — until you do, and then the details below decide whether your service survives a load spike.

## Generations 0, 1, and 2

The heap is split into three generations, based on the observation that most objects die young:

- **Gen 0** — newly allocated objects. Collected most often; a collection typically takes well under a millisecond for a small heap.
- **Gen 1** — objects that survived one Gen 0 collection. A buffer between the short-lived and the long-lived.
- **Gen 2** — objects that survived Gen 1. Long-lived data (caches, singletons, configuration). Gen 2 collections are the expensive ones: they scan the whole managed heap.

Promotion is one-way: an object that survives a collection moves up a generation. A Gen 0 collection only examines Gen 0; a Gen 2 (full) collection examines everything.

## The Large Object Heap (LOH)

Any object larger than **85,000 bytes** goes straight to the Large Object Heap, which is collected only during Gen 2 collections. Historically the LOH was never compacted, so repeatedly allocating and freeing large arrays (for example, 100 KB buffers in a hot loop) fragmented it badly. Modern .NET compacts the LOH on demand (`GCSettings.LargeObjectHeapCompactionMode`) and, since .NET 8, can compact it automatically when fragmentation is high. The practical rule still stands: reuse large buffers with `ArrayPool<T>` instead of allocating them per request.

## Ephemeral vs Full Collections

Gen 0 and Gen 1 collections are called **ephemeral** collections: they are short, frequent, and cheap. A **full** collection (Gen 2) scans every live object and is the one that shows up as a pause in latency graphs. If your telemetry shows frequent Gen 2 collections, something is churning long-lived memory — usually a cache that grows without bound, or large objects being allocated in a loop.

## Background GC

On multi-core machines, Gen 2 collections run as **background GC**: the ephemeral generations keep collecting on the foreground while Gen 2 is swept concurrently, so application threads are paused only briefly. Background GC is the default for server workloads. You can observe it with `dotnet-counters` (`gc-heap-size`, `gen-2-gc-count`) or the `GC` event source in `dotnet-trace`.

## Pinning

Passing a managed array to native code pins it: the GC must not move it while the native call runs. Pinning is done with `fixed` or `GCHandle.Alloc(obj, GCHandleType.Pinned)`. A pinned object blocks compaction of its segment, so pinning many objects — or pinning one for a long time — fragments the heap. Prefer `Memory<T>` / `Span<T>` interop patterns that pin only for the duration of a call.

## Finalizers vs IDisposable

A **finalizer** (`~MyClass()`) runs on a dedicated finalizer thread when the GC collects an unreachable object that has one. It is a last-resort safety net for unmanaged resources, not a cleanup strategy: it runs late, on an unknown thread, and objects with finalizers survive one extra collection (they are promoted before finalization runs).

**IDisposable** is the real cleanup mechanism: deterministic, synchronous, and under your control. The pattern is:

```csharp
public sealed class FileHandle : IDisposable
{
    private readonly SafeFileHandle _handle;
    private bool _disposed;

    public void Dispose()
    {
        if (_disposed) return;
        _handle.Dispose();   // release unmanaged resource now
        _disposed = true;
        GC.SuppressFinalize(this); // no finalizer needed anymore
    }
}
```

Rule of thumb: implement `IDisposable` for anything holding an unmanaged resource; add a finalizer only if the unmanaged resource could leak when `Dispose` is never called; call `GC.SuppressFinalize(this)` from `Dispose` so the finalizer queue stays empty.

## GC.Collect — When to Call It

Almost never. Forcing a collection (`GC.Collect()`) disrupts the generational hypothesis: it promotes short-lived objects into higher generations, making the next collections more expensive. The legitimate cases are rare — a benchmark warm-up, a known idle window after a huge transient allocation, or a test that needs a deterministic collection. In production code, treat a `GC.Collect()` call as a smell.

## Server vs Workstation GC

- **Workstation GC** (default for console/desktop apps): one heap, one GC thread, tuned for low latency and small memory.
- **Server GC** (default for ASP.NET Core): one heap per logical processor, GC threads in parallel, tuned for throughput at the cost of higher memory use.

Switch explicitly in the project file:

```xml
<PropertyGroup>
  <ServerGarbageCollection>true</ServerGarbageCollection>
</PropertyGroup>
```

A containerised API with a memory limit should usually keep Server GC but set a heap hard limit (`DOTNET_GCHeapHardLimit`) so the GC does not assume it owns the whole machine.

## Memory Pressure APIs

When you allocate unmanaged memory the GC cannot see, tell it: `GC.AddMemoryPressure(bytes)` before allocating and `GC.RemoveMemoryPressure(bytes)` after freeing. Without this, the GC underestimates memory use and collects too rarely, which can push a process into an out-of-memory kill. `GC.GetTotalMemory(forceFullCollection: false)` and `GC.GetGCMemoryInfo()` give you the numbers to watch in health checks.

## Key Takeaways

- Generations encode object lifetime: Gen 0 is cheap and frequent, Gen 2 is a full-heap scan — frequent Gen 2 collections mean a leak or churn in long-lived data.
- Objects over 85,000 bytes land on the LOH; reuse large buffers with `ArrayPool<T>` instead of allocating them per request.
- Finalizers are a safety net, not cleanup: implement `IDisposable`, dispose deterministically, and call `GC.SuppressFinalize(this)`.
- Never call `GC.Collect()` in production code except for a measured, deliberate reason — it promotes objects and makes later collections slower.
- Server GC trades memory for throughput; in containers, pair it with a heap hard limit so the GC respects the cgroup.
