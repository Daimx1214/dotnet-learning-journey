# ASP.NET Core Request Body Buffering: Reading the Body Twice

By default, `HttpRequest.Body` is a forward-only network stream: once
middleware or model binding reads it, it is gone. `Request.EnableBuffering()`
swaps in a buffering stream so the body can be re-read — the standard fix
for logging middleware, signature verification, or any code that needs the
raw body after binding.

## The basic pattern

```csharp
app.Use(async (context, next) =>
{
    context.Request.EnableBuffering();

    using var reader = new StreamReader(
        context.Request.Body, leaveOpen: true);
    var body = await reader.ReadToEndAsync();
    Console.WriteLine($"Body: {body}");

    // Rewind so model binding / the endpoint can read it again.
    context.Request.Body.Position = 0;

    await next(context);
});
```

Two details do all the work: `leaveOpen: true` stops the `StreamReader`
from disposing the underlying stream, and `Position = 0` rewinds before
calling `next`. Forget the rewind and the endpoint sees an empty body —
the most common buffering bug.

## Buffer threshold and disk spill

`EnableBuffering(bufferThreshold, bufferLimit)` controls where bytes live:

- Up to `bufferThreshold` (default 30 KB) the body is kept in memory.
- Beyond that it spills to a temp file on disk.
- Beyond `bufferLimit` (default: unlimited) reads throw.

So a 10 KB JSON body stays in RAM, while a 50 MB upload lands on disk.
That is safe but slow, which is why buffering should be enabled
selectively (specific routes), not globally for upload endpoints.

## Worked scenario: form + JSON double-read

A webhook endpoint must verify an HMAC signature over the raw bytes and
then deserialize the JSON. Without buffering you would have to choose one:

```csharp
app.MapPost("/webhook", async (HttpRequest request) =>
{
    request.EnableBuffering();

    using var ms = new MemoryStream();
    await request.Body.CopyToAsync(ms);
    var raw = ms.ToArray();
    if (!VerifySignature(raw, request.Headers["X-Signature"]))
        return Results.Unauthorized();

    request.Body.Position = 0;
    var payload = await JsonSerializer.DeserializeAsync<Payload>(request.Body);
    return Results.Ok();
});
```

The same pattern covers "log the body, then let `[FromBody]` binding read
it" and "read form fields, then read the raw body" cases. Note that form
parsing also consumes the stream, so buffering must be enabled **before**
anything touches `Request.Form` or `Request.Body`.

## Middleware ordering

`EnableBuffering` must run before the first reader. Put the buffering
middleware early in the pipeline, before authentication handlers or
endpoint filters that read the body. Enabling it after the body was
already consumed does nothing useful — the bytes are already gone and the
rewind position points at an empty stream.

## Memory / DoS caution

Buffering removes the natural back-pressure of streaming: the whole body
is materialized in memory or on disk. An attacker sending many large
bodies can exhaust memory (below the threshold) or disk (above it).
Mitigations:

- Set a sane `bufferLimit` and a request size limit
  (`[RequestSizeLimit]` or Kestrel's `MaxRequestBodySize`).
- Only buffer on routes that truly need a second read.
- Never buffer file-upload endpoints; stream those instead.

## Key Takeaways

- `EnableBuffering()` makes `Request.Body` re-readable; rewind with
  `Body.Position = 0` after each read.
- Use `leaveOpen: true` on readers so the stream survives.
- Bodies over the 30 KB default threshold spill to disk; set a
  `bufferLimit` to cap abuse.
- Enable buffering before any other body/form access, and only on routes
  that need it — it is a memory/DoS trade-off, not a free default.
