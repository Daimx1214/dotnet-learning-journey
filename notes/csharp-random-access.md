# Random Access Files in C#

Reading a file sequentially is fine when you need all of it, but sometimes
you need one record from the middle of a huge file — a single frame, a
fixed-size record, a header at a known offset. `FileStream.Seek` provides
random access: jump to any byte offset and read or write from there.

## Seeking and Reading

```csharp
using var stream = new FileStream("data.bin", FileMode.Open, FileAccess.Read);

// Jump to byte 1024 from the start of the file
stream.Seek(1024, SeekOrigin.Begin);

byte[] buffer = new byte[64];
int read = stream.Read(buffer, 0, buffer.Length);
Console.WriteLine($"Read {read} bytes at position {stream.Position}");
```

`SeekOrigin` controls the reference point: `Begin` (absolute offset),
`Current` (relative to the current position), and `End` (relative to the end
of the file, so the offset is usually negative):

```csharp
// Read the last 16 bytes (for example a footer)
stream.Seek(-16, SeekOrigin.End);
```

Setting `stream.Position` directly is equivalent to seeking from `Begin`.

## Fixed-Size Records

Random access shines with fixed-size records, where record N starts at
`N * recordSize` — an O(1) lookup with no scanning:

```csharp
const int RecordSize = 128;

static byte[] ReadRecord(FileStream stream, long index)
{
    stream.Seek(index * RecordSize, SeekOrigin.Begin);
    byte[] record = new byte[RecordSize];
    stream.ReadExactly(record);
    return record;
}
```

`ReadExactly` (available since .NET 7) keeps reading until the buffer is
full or throws `EndOfStreamException`, removing the partial-read loop that
`Read` normally requires.

## Updating a Record in Place

Opening with `FileAccess.ReadWrite` lets you overwrite bytes without
rewriting the whole file:

```csharp
using var stream = new FileStream("data.bin", FileMode.Open, FileAccess.ReadWrite);
stream.Seek(5 * RecordSize, SeekOrigin.Begin);
stream.Write(updatedRecord, 0, RecordSize);
stream.Flush();
```

## Memory-Mapped Files

For very large files accessed repeatedly, `MemoryMappedFile` maps the file
into virtual memory and lets the OS page data in on demand:

```csharp
using System.IO.MemoryMappedFiles;

using var mmf = MemoryMappedFile.CreateFromFile("data.bin", FileMode.Open);
using var accessor = mmf.CreateViewAccessor();
int value = accessor.ReadInt32(1024); // read an int at offset 1024
```

## Pitfalls

- `Read` may return fewer bytes than requested even before end of file.
  Loop until you have enough, or use `ReadExactly`.
- Seeking beyond the end and then writing creates a gap filled with zero
  bytes; the file grows to include the gap.
- A stream opened with `FileAccess.Read` throws `NotSupportedException` on
  `Write`, and a non-seekable stream (for example a network stream) throws
  on `Seek` — check `stream.CanSeek` when the source is unknown.
- Buffered streams can hide the real file position; `Position` accounts for
  the buffer, but mixing raw handle access with a `FileStream` does not.
- Random writes are not atomic. A crash mid-update can leave a torn record;
  databases solve this with write-ahead logs.

## Key Takeaways

- `Seek` plus `Position` give O(1) access to any byte offset in a file.
- Fixed-size records make record lookup a single multiplication and seek.
- Use `ReadExactly` to avoid partial-read bugs.
- `MemoryMappedFile` suits repeated random access to very large files.
