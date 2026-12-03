# Text Encodings in .NET

## Characters Are Not Bytes

A `string` in .NET is a sequence of UTF-16 code units. A file, a network stream, or a database column holds bytes. An **encoding** is the rule that translates between the two. Picking the wrong encoding does not throw — it silently produces the wrong characters, which is why encoding bugs are usually mojibake (garbled text) rather than exceptions.

## UTF-8, UTF-16, and ASCII

- **UTF-8** encodes ASCII characters in one byte and other characters in two to four bytes. It is the default for the web, JSON, and most files, and it is the encoding `Encoding.UTF8` gives you.
- **UTF-16** encodes most characters in two bytes (a surrogate pair, four bytes, for characters outside the Basic Multilingual Plane). This is how .NET stores strings in memory.
- **ASCII** covers only the 128 characters 0–127. Anything outside that range cannot be represented; `Encoding.ASCII` replaces it with `?` on encode. It is a subset of UTF-8, never a general-purpose choice.

## Encoding.UTF8 and the BOM

`Encoding.UTF8` returns a UTF-8 encoding **without** a byte order mark (BOM) by default. The BOM, also called the preamble, is the three bytes `EF BB BF` written at the start of a file to signal "this is UTF-8". To write a BOM explicitly, use `new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)`. A BOM is useful for tools that guess encodings (Notepad, Excel), but it is harmful inside protocols that do not expect it — a BOM at the start of a JSON payload, for example, breaks strict parsers. `StreamReader` detects and strips a BOM automatically.

```csharp
byte[] bytes = Encoding.UTF8.GetBytes("café"); // c,a,f take 1 byte each; é takes 2
Console.WriteLine(bytes.Length);               // 5, not 4
string back = Encoding.UTF8.GetString(bytes);  // café
```

## StreamReader Detection

`StreamReader` accepts a `detectEncodingFromByteOrderMarks` flag (true by default in the common constructors). When it is on, the reader inspects the first bytes for a BOM and switches to UTF-8, UTF-16LE, UTF-16BE, or UTF-32 accordingly; otherwise it uses the encoding you passed (UTF-8 by default). Detection only works from a BOM — a UTF-8 file written without a BOM is indistinguishable from other encodings by inspection, so always know the encoding of files you read, or agree on UTF-8 without a BOM.

## Encoding.GetEncoding

`Encoding.GetEncoding` looks up an encoding by name or code page, for example `Encoding.GetEncoding("windows-1252")` or `Encoding.GetEncoding(1252)`. On .NET Core, many legacy code pages are not available until you register the provider:

```csharp
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
Encoding latin1 = Encoding.GetEncoding("windows-1252");
```

Without that registration, `GetEncoding` throws for code pages outside the built-in set (UTF-8, UTF-16, UTF-32, ASCII, Latin-1). Prefer UTF-8 for anything new; reach for a code page only when reading legacy data that was actually written in it.

## Transcoding Pitfalls

Converting text from one encoding to another means decoding bytes to a string and re-encoding — never reinterpret raw bytes as if they were already in the target encoding. The classic bug is reading a UTF-8 file as Windows-1252: each byte of a multi-byte character becomes a separate Latin-1 character ("café" becomes "cafÃ©"). Another pitfall is `Encoding.Default`, which is UTF-8 on .NET Core but the system ANSI code page on .NET Framework — code that depends on it behaves differently on different machines. Always pass an encoding explicitly.

## Invalid Sequences and Replacement Fallback

Decoding bytes that are not valid in the chosen encoding does not throw by default. The decoder's **replacement fallback** substitutes U+FFFD (�) for each invalid sequence, so data loss is silent. If you need strictness, build the encoding with `throwOnInvalidBytes: true`:

```csharp
var strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
byte[] bad = [0xFF, 0xFE, 0x41];
try
{
    string text = strict.GetString(bad);
}
catch (DecoderFallbackException ex)
{
    Console.WriteLine($"Invalid UTF-8 at byte index {ex.Index}");
}
```

Use strict decoding when validating untrusted input, and replacement fallback only when you must display damaged text rather than reject it.

## Key Takeaways

- A .NET `string` is UTF-16 in memory; bytes on disk or on the wire need an explicit encoding to convert.
- UTF-8 is the default for new work; ASCII cannot represent anything beyond 0–127 and silently emits `?`.
- The BOM (`EF BB BF`) signals UTF-8 but must not appear inside payloads like JSON; `StreamReader` detects and strips it.
- Register `CodePagesEncodingProvider` before using legacy code pages with `Encoding.GetEncoding`.
- Never rely on `Encoding.Default`, and never decode bytes with the wrong encoding — it produces mojibake, not an error.
- Invalid byte sequences are silently replaced with U+FFFD unless you use a strict encoding with `throwOnInvalidBytes: true`.
