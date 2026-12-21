# Tar Archives in .NET: System.Formats.Tar

Since .NET 7, `System.Formats.Tar` in the base class library covers tar archives:
`TarFile` for one-call directory archive/extract, and `TarReader`/`TarWriter` for
streaming control — useful for deployment tooling, backups, and Unix interop.

## The one-call API: TarFile

```csharp
using System.Formats.Tar;

TarFile.CreateFromDirectory(@"C:\app\publish", @"C:\backups\publish.tar",
    includeBaseDirectory: false);
TarFile.ExtractToDirectory(@"C:\backups\publish.tar", @"C:\app\restored",
    overwriteFiles: true);
```

`includeBaseDirectory: false` stores contents at the archive root; `true` puts them
under a top folder. The `overwriteFiles` parameter arrived in .NET 8 (.NET 7 throws if
a target exists). Async and stream-based overloads also exist.

## Streaming with TarWriter and TarReader

To choose or rename entries, write them explicitly:

```csharp
using System.Formats.Tar;

await using var fileStream = File.Create("release.tar");
await using var writer = new TarWriter(fileStream, TarEntryFormat.Pax, leaveOpen: false);

await writer.WriteEntryAsync(@"C:\app\publish\app.dll", "bin/app.dll");
await writer.WriteEntryAsync(@"C:\app\publish\appsettings.json", "appsettings.json");
```

`WriteEntry` takes a file plus its in-archive name (forward slashes, tar-style). For
generated content, construct a `PaxTarEntry`, set its `DataStream`, and pass it to
`writer.WriteEntry(entry)`. Pax handles long paths and non-ASCII names cleanly.

Reading is symmetric:

```csharp
await using var reader = new TarReader(File.OpenRead("release.tar"));
TarEntry? entry;
while ((entry = await reader.GetNextEntryAsync(copyData: false)) is not null)
{
    Console.WriteLine($"{entry.EntryType,-12} {entry.Name} ({entry.Length} bytes)");
    if (entry.EntryType == TarEntryType.RegularFile)
        entry.ExtractToFile(Path.Combine("out", entry.Name), overwrite: true);
}
```

With `copyData: false`, the entry's `DataStream` is only valid until the next
`GetNextEntry` call — extract or copy it first. `copyData: true` buffers it in memory,
convenient for small entries, wasteful for large ones.

## Entry types

`TarEntryType` distinguishes `RegularFile`, `Directory`, `SymbolicLink`, `HardLink`,
and metadata entries like `GlobalExtendedAttributes`. Decide what to do with links:
recreating a symlink pointing outside the destination is a classic escape hatch, so
many extractors skip links or validate their targets.

## Pairing with gzip: .tar.gz

Tar itself does no compression. The ubiquitous `.tar.gz` is just a tar stream wrapped
in a `GZipStream` from `System.IO.Compression`:

```csharp
using System.Formats.Tar;
using System.IO.Compression;

// Write .tar.gz (reading mirrors this with CompressionMode.Decompress)
await using var fileStream = File.Create("release.tar.gz");
await using var gzip = new GZipStream(fileStream, CompressionLevel.Optimal);
await using var writer = new TarWriter(gzip, TarEntryFormat.Pax);
await writer.WriteEntryAsync("app.dll", "bin/app.dll");
```

Both layers are streams, so nothing is fully buffered — right for huge archives.

## Safety: path traversal on extraction

Entry names are attacker-controlled if the archive came from anyone else: an entry
named `../../evil.dll` must not land outside the destination.
`TarFile.ExtractToDirectory` guards against this; manual `TarReader` extraction must
validate every path:

```csharp
string destinationRoot = Path.GetFullPath("out");
string targetPath = Path.GetFullPath(Path.Combine(destinationRoot, entry.Name));

if (!targetPath.StartsWith(destinationRoot + Path.DirectorySeparatorChar,
                           StringComparison.Ordinal))
{
    throw new InvalidOperationException($"Entry escapes destination: {entry.Name}");
}
```

Apply the same suspicion to symlink targets; tar also preserves Unix permission bits,
a feature for deployment archives and a risk for untrusted ones.

## Key Takeaways

- `System.Formats.Tar` (.NET 7+) provides `TarFile` for whole-directory archive/extract
  and `TarReader`/`TarWriter` for streaming control.
- Tar does not compress; wrap the stream in `GZipStream` for `.tar.gz`.
- With `copyData: false`, an entry's data stream is only valid until the next entry.
- Never extract untrusted entry names without checking the resolved path stays inside
  the destination directory.
