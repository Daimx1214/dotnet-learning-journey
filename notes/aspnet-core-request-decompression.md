# Request Decompression Middleware in ASP.NET Core

Request decompression lets clients send a compressed request body (gzip, Brotli, or deflate) and have ASP.NET Core decompress it transparently before the body reaches your endpoint. Response compression (`UseResponseCompression`) is the familiar counterpart, but request decompression is opt-in and off by default — and for good reason.

## Enabling Request Decompression

```csharp
var builder = WebApplication.CreateBuilder(args);

// Opt in to the providers you want to accept.
builder.Services.AddRequestDecompression(options =>
{
    options.Providers.Add<GzipDecompressionProvider>();
    options.Providers.Add<BrotliDecompressionProvider>();
    options.Providers.Add<DeflateDecompressionProvider>();
});

var app = builder.Build();
app.UseRequestDecompression();

app.MapPost("/upload", (MyPayload payload) => Results.Ok(payload));
app.Run();
```

The middleware reads the `Content-Encoding` header, picks the matching provider, and replaces `Request.Body` with a decompressing stream. Your endpoint code never knows the difference — model binding and `ReadFromJsonAsync` just work. If no provider matches the encoding, the request passes through untouched.

## How the Client Sends a Compressed Request

```csharp
using var handler = new HttpClientHandler
{
    AutomaticDecompression = DecompressionMethods.None // we compress manually
};
using var client = new HttpClient(handler);

var json = """{ "name": "Daim", "score": 42 }""";
await using var compressed = new MemoryStream();
await using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
{
    await using var writer = new StreamWriter(gzip);
    await writer.WriteAsync(json);
}
compressed.Position = 0;

using var content = new StreamContent(compressed);
content.Headers.ContentEncoding.Add("gzip");
content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

var response = await client.PostAsync("https://localhost:5001/upload", content);
```

The key is the `Content-Encoding: gzip` header — without it, the middleware ignores the body. The main payoff is large JSON payloads, file uploads, and bulk imports, where compression can cut the bytes on the wire by 70–90%.

## Security Risks: Why It Is Opt-In

Decompression is a classic attack surface. Three risks matter most:

```csharp
builder.Services.AddRequestDecompression(options =>
{
    // Cap the decompressed size: a 1 KB "zip bomb" can expand to gigabytes.
    options.Providers.Add<GzipDecompressionProvider>();
    // NOTE: there is no built-in max-size setting on the middleware itself;
    // enforce limits with RequestSizeLimit / DisableRequestSizeLimit instead.
});

app.MapPost("/upload", (MyPayload payload) => Results.Ok())
   .DisableRequestSizeLimit(); // avoid this on public endpoints
```

- **Zip bombs**: a tiny compressed body can expand to an enormous size and exhaust memory or disk. Keep Kestrel's default 30 MB request-body limit (or set a smaller `RequestSizeLimit`) on decompression endpoints.
- **CPU exhaustion**: decompression is CPU-heavy, so an attacker can burn server CPU with many small compressed requests. Rate-limit public endpoints that accept compressed bodies.
- **Content-type confusion**: decompression happens before model binding, so validate the decompressed content exactly as you would a plain body — never trust it because it arrived compressed.

## Key takeaways

- `AddRequestDecompression` + `UseRequestDecompression` transparently decompress gzip, Brotli, or deflate request bodies based on the `Content-Encoding` header.
- The client must set `Content-Encoding`; without it the body passes through unchanged.
- Biggest win is large JSON payloads and bulk uploads; small requests gain nothing and cost CPU.
- It is opt-in because of zip-bomb and CPU-exhaustion risks — keep request-size limits and rate limiting on public endpoints.
- Do not confuse it with `UseResponseCompression`, which compresses responses the server sends back.
