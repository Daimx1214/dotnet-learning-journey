# FileSystemWatcher in C#

`FileSystemWatcher` (in `System.IO`) raises events when files or directories
change: a config file is edited, a drop folder receives an upload, logs are
rotated. It wraps OS facilities (ReadDirectoryChangesW on Windows, inotify
on Linux), so it is efficient — no polling loop burning CPU. It is also
famously quirky, and naive handlers misbehave in predictable ways.

## Basic Usage

```csharp
using var watcher = new FileSystemWatcher(@"C:\drop", "*.csv")
{
    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite,
    IncludeSubdirectories = false,
    EnableRaisingEvents = true
};

watcher.Created += (_, e) => Console.WriteLine($"Created: {e.FullPath}");
watcher.Changed += (_, e) => Console.WriteLine($"Changed: {e.FullPath}");
watcher.Deleted += (_, e) => Console.WriteLine($"Deleted: {e.FullPath}");
watcher.Renamed += (_, e) =>
    Console.WriteLine($"Renamed: {e.OldFullPath} -> {e.FullPath}");
watcher.Error   += (_, e) => Console.WriteLine($"Error: {e.GetException()}");
```

Events fire on thread-pool threads, not the UI thread, so marshal back if
you touch UI controls. Keep a reference to the watcher — if it is garbage
collected, events silently stop.

## NotifyFilter

`NotifyFilter` decides which kinds of changes raise events. The default is
`FileName | DirectoryName | LastWrite`. Common flags:

| Flag | Fires when |
|------|------------|
| `FileName` | File created, deleted, or renamed |
| `DirectoryName` | Directory created, deleted, or renamed |
| `LastWrite` | File content last-write time changes |
| `Size` | File size changes |
| `Attributes` | File attributes change |

Narrowing the filter reduces noise. Note that a rename needs `FileName`
(or `DirectoryName`) in the filter, or the `Renamed` event never fires.

## Duplicate Event Storms

One logical save often raises several events. Editors like Notepad and
Visual Studio write via temp files, truncate-then-write, or touch attributes,
so a single Ctrl+S can produce two or three `Changed` events, sometimes a
`Deleted` + `Created` pair. Also, `Created` fires the moment the file
appears — often while it is still being written and locked.

Standard defences:

- **Debounce:** on each event, reset a timer (e.g. 300–500 ms); only act
  when events stop arriving.
- **Retry open:** try to open the file with `FileShare.None`; if it throws
  `IOException`, wait briefly and retry a few times.
- **Deduplicate:** ignore repeat events for the same path within a short
  window if the file's length and last-write time are unchanged.

## Buffer Overflow and the Error Event

Events are queued in an internal buffer (`InternalBufferSize`, default
8 KB). If changes arrive faster than your handlers consume them — say a
build drops thousands of files — the buffer overflows, events are **lost**,
and the `Error` event fires with an `InternalBufferOverflowException`.
Raising `InternalBufferSize` (up to 64 KB) helps, but the real fix is fast
handlers: enqueue the path and process it on another thread. On overflow,
rescan the directory to reconcile state, since you no longer know what you
missed.

## Key Takeaways

- `FileSystemWatcher` gives OS-backed change notifications without polling,
  but events arrive on thread-pool threads.
- Set `NotifyFilter` deliberately; renames need the `FileName` flag.
- Expect duplicate events per save — debounce and retry opening files that
  may still be written.
- Keep handlers fast and handle `Error`: buffer overflow silently drops
  events unless you rescan.
- Hold a reference to the watcher for as long as you need events.
