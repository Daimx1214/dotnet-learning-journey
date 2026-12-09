# SafeHandle in C#

`SafeHandle` is the .NET way to own a native OS handle — a file handle, a registry key, a window handle — without leaking it or using it after it has been freed. It wraps an `IntPtr` with a reference count and a finalizer, so the handle is released exactly once, even if the code that owns it throws or forgets to dispose.

## The Problem SafeHandle Solves

A raw `IntPtr` handle has no owner. If the owning object is garbage-collected before `CloseHandle` runs, the handle leaks. Worse, if the handle is closed while another thread is still using it, the OS can recycle the numeric value for a different object, and the stale `IntPtr` then operates on the wrong resource. `SafeHandle` fixes both: it reference-counts active uses and guarantees a single release.

```csharp
// Dangerous: a raw IntPtr can be closed twice or used after closing.
IntPtr raw = CreateFile("data.bin", ...);
CloseHandle(raw);
CloseHandle(raw); // Second close may close an unrelated, recycled handle.

// Safe: the handle is owned, reference-counted, and released once.
SafeFileHandle safe = File.OpenHandle("data.bin");
safe.Dispose(); // Releases exactly once; a second Dispose is a no-op.
```

## SafeFileHandle and Friends

The framework ships ready-made handles for common resources:

```csharp
using SafeFileHandle handle = File.OpenHandle("data.bin", FileMode.Open, FileAccess.Read);

using FileStream stream = new FileStream(handle, FileAccess.Read);
using var reader = new StreamReader(stream);
Console.WriteLine(await reader.ReadToEndAsync());
```

Other built-in types include `SafeWaitHandle` (for `WaitHandle` objects), `SafeRegistryHandle`, and `SafeMemoryMappedFileHandle`. When you open a file with `File.OpenHandle`, you get a `SafeFileHandle` you can pass to APIs that accept one, or wrap in a `FileStream`.

## Writing Your Own SafeHandle

To wrap a handle type the framework does not cover, derive from `SafeHandle` and implement `ReleaseHandle()`:

```csharp
internal sealed class SafeLibraryHandle : SafeHandle
{
    // 0 means "invalid" for a module handle.
    public SafeLibraryHandle() : base(invalidHandleValue: IntPtr.Zero, ownsHandle: true)
    {
    }

    public override bool IsInvalid => handle == IntPtr.Zero;

    protected override bool ReleaseHandle()
    {
        return FreeLibrary(handle);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeLibrary(IntPtr hModule);
}
```

Three rules govern a correct subclass: pass the right invalid value to the base constructor (`IntPtr.Zero` or `-1`, depending on the API), implement `IsInvalid` so the runtime can tell a never-acquired handle from a live one, and make `ReleaseHandle` return `true` only when the release actually succeeded. `ReleaseHandle` runs in a constrained execution region, so it must not allocate or throw — keep it to a single native call.

## CriticalHandle vs SafeHandle

| Feature | `SafeHandle` | `CriticalHandle` |
| --- | --- | --- |
| Reference counting | Yes — `DangerousAddRef` / `DangerousRelease` | No |
| Finalization | Runs `ReleaseHandle` via a critical finalizer | Same |
| Thread safety | Safe to use across threads while referenced | Caller must guarantee the handle stays alive |
| Performance | Slight overhead from ref-counting | Slightly faster, no ref-count |

`CriticalHandle` is the lighter, older primitive. It exists for cases where the handle's lifetime is already guaranteed by the caller and the ref-counting overhead is measurable. In new code, use `SafeHandle`: the reference counting is what prevents the use-after-free race, and the cost is negligible for anything that is not called millions of times per second.

## P/Invoke with SafeHandle

The marshaller understands `SafeHandle` directly — pass it as a parameter and the runtime keeps the handle alive for the duration of the call:

```csharp
[DllImport("kernel32.dll", SetLastError = true)]
private static extern bool ReadFile(
    SafeFileHandle hFile,
    byte[] lpBuffer,
    int nNumberOfBytesToRead,
    out int lpNumberOfBytesRead,
    IntPtr lpOverlapped);

using SafeFileHandle handle = File.OpenHandle("data.bin");
byte[] buffer = new byte[1024];
ReadFile(handle, buffer, buffer.Length, out int read, IntPtr.Zero);
```

The marshaller calls `DangerousAddRef` before the native call and `DangerousRelease` after it, so the finalizer cannot close the handle mid-call. With a raw `IntPtr` you would need a `GC.KeepAlive` after the call to get the same guarantee — and forgetting it is a classic intermittent crash.

When you must extract the raw value (for an API that takes an `IntPtr`), use `DangerousGetHandle()` only inside a `DangerousAddRef` / `DangerousRelease` pair:

```csharp
bool addedRef = false;
try
{
    handle.DangerousAddRef(ref addedRef);
    IntPtr raw = handle.DangerousGetHandle();
    // Use raw here; the handle cannot be closed while addedRef is held.
}
finally
{
    if (addedRef)
    {
        handle.DangerousRelease();
    }
}
```

## The Dispose Pattern with SafeHandle

Owning a `SafeHandle` field makes the dispose pattern trivial: the handle's own finalizer is the safety net, and your `Dispose` just disposes the handle.

```csharp
public sealed class NativeResource : IDisposable
{
    private readonly SafeLibraryHandle _handle;
    private bool _disposed;

    public NativeResource(string libraryPath)
    {
        _handle = LoadLibrary(libraryPath);
        if (_handle.IsInvalid)
        {
            throw new InvalidOperationException("Failed to load library.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _handle.Dispose(); // SafeHandle.Dispose is idempotent.
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeLibraryHandle LoadLibrary(string lpLibFileName);
}
```

You do not need a finalizer on `NativeResource` itself: `SafeHandle` has a critical finalizer that releases the handle even if `Dispose` is never called. Your class only needs `Dispose` for deterministic cleanup.

## Key Takeaways

- `SafeHandle` owns a native handle with reference counting and a critical finalizer, so it is released exactly once and never used after closing.
- Use the built-in handles (`SafeFileHandle`, `SafeWaitHandle`) when they fit; subclass `SafeHandle` and implement `ReleaseHandle` for other handle types.
- Pass `SafeHandle` directly to P/Invoke signatures — the marshaller keeps it alive for the call; never pass a raw `IntPtr` you extracted without `DangerousAddRef`.
- Prefer `SafeHandle` over `CriticalHandle` in new code; the ref-counting is what prevents use-after-free races.
- A class that owns a `SafeHandle` needs no finalizer of its own — dispose the handle and call `GC.SuppressFinalize`.
