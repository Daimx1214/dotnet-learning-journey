# Utf8JsonWriter: Streaming JSON in C# Without Building a DOM

`System.Text.Json.Utf8JsonWriter` writes JSON token by token straight to a
stream or buffer. Nothing is held in memory as a document tree, so it is
the right tool for large payloads, generated reports, and hot paths where
allocations matter.

## Basic usage

The writer is a forward-only state machine: open objects/arrays, write
properties and values, close them in reverse order.

```csharp
using System.Text;
using System.Text.Json;

using var stream = new MemoryStream();
using (var writer = new Utf8JsonWriter(stream,
           new JsonWriterOptions { Indented = true }))
{
    writer.WriteStartObject();
    writer.WriteString("name", "Ayesha");
    writer.WriteNumber("age", 21);
    writer.WriteStartArray("skills");
    writer.WriteStringValue("C#");
    writer.WriteStringValue("SQL");
    writer.WriteEndArray();
    writer.WriteEndObject();
    writer.Flush();
}

Console.WriteLine(Encoding.UTF8.GetString(stream.ToArray()));
```

Output:

```json
{
  "name": "Ayesha",
  "age": 21,
  "skills": [
    "C#",
    "SQL"
  ]
}
```

## Flushing and buffering

The writer buffers internally (it writes through an `IBufferWriter<byte>`
or a stream). Call `Flush()` when a chunk must reach the destination now,
for example after each record in a long export, and `FlushAsync()` when
writing to a network stream so you do not block a thread. Disposing the
writer also flushes, but explicit flushes give you control over latency
and memory: without them, a huge document could sit in the buffer.

## Options that matter

- `Indented = true` pretty-prints with two-space indent (as above). Leave
  it off for wire payloads; it only adds bytes.
- `SkipValidation = true` disables the writer's structural checks (for
  example, it will no longer throw if you write a property name outside an
  object). It is slightly faster but turns bugs into invalid JSON sent to
  clients, so use it only in measured hot paths.
- `Encoder` controls escaping; `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`
  keeps characters like `+` and non-ASCII text unescaped when the consumer
  is known to handle UTF-8.

## Worked example: streaming many records

Writing 100,000 order rows with a DOM (`JsonNode`) means building
100,000 objects in memory first. With the writer, memory stays roughly
constant regardless of row count:

```csharp
writer.WriteStartArray();
foreach (var order in orders)          // orders can be a lazy stream
{
    writer.WriteStartObject();
    writer.WriteNumber("id", order.Id);
    writer.WriteNumber("total", order.Total);
    writer.WriteEndObject();
}
writer.WriteEndArray();
writer.Flush();
```

Each object is encoded and handed to the buffer immediately; peak memory
is the buffer size, not the document size.

## Writer vs JsonNode vs JsonSerializer

| Approach | Memory | Best for |
| --- | --- | --- |
| `Utf8JsonWriter` | O(buffer) | Large/generated output, streaming |
| `JsonNode` DOM | O(document) | Building/editing JSON you need to inspect |
| `JsonSerializer` | O(object graph) | POCOs in/out, the default choice |

Reach for the writer when the shape is known in code and the volume is
large or unbounded; reach for the serializer when you have a typed object;
reach for the DOM when you must navigate or mutate existing JSON.

## Key Takeaways

- `Utf8JsonWriter` streams JSON token by token with near-constant memory.
- `Flush()` / `FlushAsync()` control when buffered bytes move onward.
- `Indented` is for humans; `SkipValidation` trades safety for speed.
- Prefer it over a `JsonNode` DOM for large or unbounded output.
