# Memory-Mapped Files in C#

A memory-mapped file maps a file's contents (or a region of it) directly
into the process's virtual address space. Reading the file becomes
reading memory: the operating system pages data in from disk on demand,
and the file can be larger than available RAM because only the pages you
touch are loaded. `MemoryMappedFile` in `System.IO.MemoryMappedFiles` is
the .NET API for this.

```csharp
using System.IO.MemoryMappedFiles;

// Map a whole file and read it through a view accessor.
using var mmf = MemoryMappedFile.CreateFromFile("data.bin");
using var accessor = mmf.CreateViewAccessor();
long length = accessor.Capacity;          // file size in bytes
int firstValue = accessor.ReadInt32(0);   // read 4 bytes at offset 0
accessor.Write(8, 42);                    // write an int at offset 8
```

No `Read` call, no buffer copy, no stream position to manage — the file
is an address range, and the accessor reads and writes typed values at
byte offsets.

## The Size Arithmetic

Memory mapping shines on large files, and the numbers explain why:

- A 1 GiB file is 1,073,741,824 bytes. Mapped in full, it occupies that
  much *virtual* address space but zero physical RAM until pages are
  touched.
- With a 4,096-byte page size, that file is 1,073,741,824 / 4,096 =
  262,144 pages. Touching one 4 KB record loads one page, not the file.
- A 64 MiB view is 67,108,864 bytes — a comfortable window for scanning
  a large file in chunks without ever holding the whole thing in memory.

Compare with `File.ReadAllBytes`: it allocates the full 1,073,741,824
bytes on the heap and reads every page up front, whether you need them
or not. For a 1 GB file that is a guaranteed large-object-heap allocation
and a full-disk read before the first byte of work happens.

## Creating and Opening Mappings

There are three ways to get a `MemoryMappedFile`, for three different
purposes:

```csharp
// 1. Map an existing file on disk (read/write by default).
using var fromFile = MemoryMappedFile.CreateFromFile("data.bin");

// 2. Map an existing file read-only.
using var readOnly = MemoryMappedFile.CreateFromFile(
    "data.bin", FileMode.Open, null, 0, MemoryMappedFileAccess.Read);

// 3. Create a named mapping backed by the page file — no file on disk.
//    This is the cross-process sharing mechanism (see below).
using var shared = MemoryMappedFile.CreateNew(
    "MySharedMap", capacity: 1024 * 1024); // 1 MiB of shared memory

// 4. Open a named mapping created by another process.
using var opened = MemoryMappedFile.OpenExisting("MySharedMap");
```

`CreateFromFile` with no capacity maps the whole file. Passing a capacity
larger than the file extends it; passing `0` means "the whole file".
`CreateNew` creates a mapping with no backing file at all — its contents
live in the system paging file and vanish when the last handle closes.

## Views and Accessors: Working With a Window

A mapping is the whole address range; a *view* is the window you actually
work through. Create a view over a slice of the file and read typed values
at offsets within it:

```csharp
using var mmf = MemoryMappedFile.CreateFromFile("records.bin");

// View bytes 1,000,000..1,064,535 (a 64 KiB window), then read a record.
using var view = mmf.CreateViewAccessor(offset: 1_000_000, size: 65_536);
int recordId = view.ReadInt32(0);        // first 4 bytes of the window
double amount = view.ReadDouble(8);      // 8 bytes at window offset 8

// Or get a raw pointer for the fastest access (unsafe).
using var streamView = mmf.CreateViewStream(1_000_000, 65_536);
```

`CreateViewAccessor` gives random access by offset (`ReadInt32`,
`ReadDouble`, `Write`, `ReadArray`). `CreateViewStream` gives a `Stream`
over the window for APIs that expect a stream. Both flush automatically
when disposed; call `Flush()` explicitly if another process must see the
change immediately.

The offset and size of a view must be aligned to the system's allocation
granularity (64 KiB on Windows) for the *offset* — the runtime handles
the alignment for you, but a view that starts mid-page on Windows will
throw unless the offset is a multiple of 64 KiB.

## Random Access Over Huge Files

The classic use case is a file too large to load: an index, a log, a
geospatial dataset, a database file. The pattern is a small accessor over
the region you need, used once, then discarded:

```csharp
// Read record #250,000 from a file of fixed 128-byte records.
const int RecordSize = 128;
long offset = 250_000L * RecordSize; // 32,000,000 — computed, not loaded

using var mmf = MemoryMappedFile.CreateFromFile("records.bin");
using var accessor = mmf.CreateViewAccessor(offset, RecordSize);
int id = accessor.ReadInt32(0);
long timestamp = accessor.ReadInt64(8);
```

Record 250,000 sits at byte offset 250,000 × 128 = 32,000,000. Only the
pages around that offset are ever read from disk — roughly 4,096 bytes
for one record, instead of the whole file. The cost of a random read is
one page fault; the cost of the same read through a `FileStream` is a
`Seek` plus a `Read` plus the buffer copy, and through `ReadAllBytes` it
is the entire file.

## Cross-Process Sharing

A *named* memory-mapped file is shared memory between processes on the
same machine. One process creates it, another opens it by name, and both
see the same bytes:

```csharp
// Process A: create and write.
using var mmf = MemoryMappedFile.CreateNew("DemoShared", 4096);
using (var accessor = mmf.CreateViewAccessor())
{
    accessor.Write(0, 20261202); // write an int at offset 0
    accessor.Flush();
}
Console.WriteLine("Press Enter to release the mapping...");
Console.ReadLine();

// Process B: open by name and read.
using var mmf = MemoryMappedFile.OpenExisting("DemoShared");
using var accessor = mmf.CreateViewAccessor();
int value = accessor.ReadInt32(0); // 20261202 — written by process A
```

This is how processes share large data without files, pipes, or sockets:
a video frame buffer shared between a capture process and a renderer, or
a cache shared between a service and its workers. The mapping itself
provides no synchronization — use a named `Mutex` or `EventWaitHandle`
alongside it to coordinate who reads and who writes, or the reader will
see torn (half-written) data.

## When Not to Use Memory-Mapped Files

- **Small files.** A 10 KB config file is cheaper to read with
  `File.ReadAllText` — mapping has setup cost (a kernel object, a view,
  page-table entries) that only pays off at scale.
- **Sequential full-file reads.** If you will read every byte exactly
  once, in order, a `FileStream` with a buffer is simpler and often
  faster — the OS readahead works better on a stream.
- **Files that change size.** A mapping is fixed at creation; growing
  the file requires creating a new mapping. Appending to a log is a
  stream's job, not a mapping's.
- **Untrusted offsets.** A corrupt index that computes an offset past the
  end of the file throws — or, with an unsafe pointer, reads arbitrary
  memory. Validate offsets before using them.

## Key Takeaways

- A memory-mapped file turns file I/O into memory access: the OS pages
  data in on demand, so a 1 GiB file (1,073,741,824 bytes, 262,144 pages
  of 4,096 bytes) costs no RAM until its pages are touched.
- `CreateFromFile` maps a file on disk; `CreateNew` creates a named
  mapping backed by the page file; `OpenExisting` opens a mapping created
  by another process.
- Views (`CreateViewAccessor`, `CreateViewStream`) are windows over a
  slice of the mapping — a 64 MiB view is 67,108,864 bytes — and offsets
  must respect the system's allocation granularity.
- Random access is the killer use case: record 250,000 of a 128-byte
  record file is at offset 250,000 × 128 = 32,000,000, and reading it
  loads one page, not the file.
- Named mappings are cross-process shared memory, but they provide no
  synchronization — coordinate readers and writers with a named `Mutex`
  or event.
- For small files, sequential full reads, or files that grow, a plain
  `FileStream` is simpler and often faster.
