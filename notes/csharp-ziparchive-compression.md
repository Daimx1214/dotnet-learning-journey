# C# ZipArchive (System.IO.Compression)

`System.IO.Compression.ZipArchive` creates, reads, and updates ZIP files in .NET without any third-party library. It works over any `Stream`, so you can zip to a file, a `MemoryStream` for an HTTP response, or a network stream.

## Creating an Archive

Open the archive in `ZipArchiveMode.Create`, add entries with `CreateEntry`, and write to each entry's stream:

```csharp
using System.IO.Compression;

using var fileStream = File.Create("backup.zip");
using var archive = new ZipArchive(fileStream, ZipArchiveMode.Create);

ZipArchiveEntry entry = archive.CreateEntry("notes/hello.txt", CompressionLevel.Optimal);
using (var writer = new StreamWriter(entry.Open()))
{
    writer.WriteLine("Hello from inside the zip.");
}

// Add an existing file in one call (extension method):
archive.CreateEntryFromFile("report.pdf", "docs/report.pdf");
```

Entry names use forward slashes for folders regardless of OS. The entry stream must be closed before creating the next entry, and the archive itself must be disposed to write the central directory — an undisposed archive produces a corrupt zip.

`CompressionLevel` options: `Optimal` (best balance), `Fastest`, `NoCompression` (store only, good for already-compressed media), and `SmallestSize` (slowest, added in .NET 6).

## Reading and Updating

```csharp
using var archive = ZipFile.OpenRead("backup.zip");
foreach (ZipArchiveEntry entry in archive.Entries)
{
    Console.WriteLine($"{entry.FullName}  {entry.Length} -> {entry.CompressedLength}");
    if (entry.FullName == "notes/hello.txt")
        entry.ExtractToFile("hello.txt", overwrite: true);
}
```

`ZipArchiveMode.Update` allows adding, replacing, and deleting entries in an existing archive, but it requires a seekable stream (a real file, not a network stream). `Read` mode works on non-seekable streams only if the archive layout permits; in practice, prefer seekable streams for reading too.

## ZipFile Helpers

For whole-directory operations, the static `ZipFile` class is shorter:

```csharp
ZipFile.CreateFromDirectory("sourceFolder", "archive.zip");
ZipFile.ExtractToDirectory("archive.zip", "outputFolder");
```

Both accept a `CompressionLevel` and an entry-name encoding overload.

## Streaming Entries

`entry.Open()` returns a stream, so large files never need to sit in memory: copy stream-to-stream with `CopyTo`/`CopyToAsync`. When creating an entry you do not know its compressed size in advance — that is fine, the archive records it when the entry stream closes.

## Pitfalls: Zip Slip

Entry names inside a zip are attacker-controlled if the zip came from someone else. A malicious entry named `../../evil.txt` will escape your output folder if you naively combine paths. Always validate the resolved destination:

```csharp
string destinationRoot = Path.GetFullPath("outputFolder");
string destinationPath = Path.GetFullPath(Path.Combine(destinationRoot, entry.FullName));

if (!destinationPath.StartsWith(destinationRoot + Path.DirectorySeparatorChar,
        StringComparison.Ordinal))
    throw new InvalidOperationException($"Entry escapes destination: {entry.FullName}");
```

(`ZipFile.ExtractToDirectory` in modern .NET already performs this check; manual extraction loops must do it themselves.) Also guard against zip bombs: check `entry.Length` totals before extracting untrusted archives.

## Key Takeaways

- `ZipArchive` over a stream with `Create`/`Read`/`Update` modes; dispose it to finalize the file.
- `CreateEntry(name, CompressionLevel)` plus `entry.Open()` streams content in and out without loading it all into memory.
- `ZipFile.CreateFromDirectory` / `ExtractToDirectory` cover the common whole-folder cases.
- Never extract untrusted entry names without a path-traversal (zip slip) check.
