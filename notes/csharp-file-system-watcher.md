# FileSystemWatcher in C#

`System.IO.FileSystemWatcher` raises events when files or directories
change. It is the building block behind hot-reload, drop-folder
processors, and config reloaders.

## Basic setup

```csharp
using var watcher = new FileSystemWatcher(@"C:\drop")
{
    Filter = "*.csv",
    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite,
    IncludeSubdirectories = false,
};

watcher.Created += (_, e) => Console.WriteLine($"Created: {e.FullPath}");
watcher.Changed += (_, e) => Console.WriteLine($"Changed: {e.FullPath}");
watcher.Deleted += (_, e) => Console.WriteLine($"Deleted: {e.FullPath}");
watcher.Renamed += (_, e) =>
    Console.WriteLine($"Renamed: {e.OldFullPath} -> {e.FullPath}");
watcher.EnableRaisingEvents = true;
```

Nothing fires until `EnableRaisingEvents` is set to `true`.

## NotifyFilter flags

| Flag | Watches |
|------|---------|
| `FileName` | create, delete, rename of files |
| `DirectoryName` | create, delete, rename of folders |
| `LastWrite` | content modification time |
| `Size` | file size changes |
| `Attributes` | attribute changes |
| `Security` | ACL changes (Windows) |

Ask only for what you need: every extra flag means more events.

## Events are noisy: debounce

Saving a file in an editor often produces several `Changed` events,
and a large copy produces `Created` long before the content is
complete. A common pattern is to debounce per path:

```csharp
var pending = new ConcurrentDictionary<string, CancellationTokenSource>();

void OnChanged(object sender, FileSystemEventArgs e)
{
    var cts = new CancellationTokenSource();
    if (pending.TryRemove(e.FullPath, out var old)) old.Cancel();
    pending[e.FullPath] = cts;

    _ = Task.Delay(500, cts.Token).ContinueWith(
        _ => ProcessFile(e.FullPath),
        TaskContinuationOptions.OnlyOnRanToCompletion);
}
```

Only the last event in a burst triggers processing, 500 ms later.

## Buffer overflow

Events are delivered through a fixed internal buffer (8 KB by
default, set via `InternalBufferSize`). If thousands of files change
at once, the buffer overflows and events are **lost**; the `Error`
event fires with an `InternalBufferOverflowException`. The correct
response is a full rescan of the directory to reconcile state.

## Worked example

A drop folder receives 1 file copied over 3 seconds. Typical events:
`Created` at t=0, then `Changed` several times as chunks land. With a
500 ms debounce, processing runs once, about 500 ms after the last
chunk, when the file is complete. Without debouncing, the first
`Changed` handler would try to read a truncated file and likely throw
a sharing-violation `IOException` because the copier still holds it.

## Pitfalls

- Handlers run on thread-pool threads; marshal to the UI thread in
  desktop apps (`SynchronizingObject` or your dispatcher).
- Network shares (SMB/NFS) may deliver delayed or no events.
- The watcher keeps the directory handle open; dispose it promptly.
- Editors that save via rename (write temp, replace) produce
  `Deleted`/`Created`/`Renamed` sequences, not a single `Changed`.
- Always handle `Error`; silent event loss corrupts incremental state.

## Key Takeaways

- `FileSystemWatcher` is event-driven but noisy; debounce per path.
- `NotifyFilter` controls which changes raise events.
- Buffer overflow loses events: rescan on `Error`.
- A `Created` event does not mean the file is fully written.
