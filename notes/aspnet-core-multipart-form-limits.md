# Multipart Form Limits in ASP.NET Core

ASP.NET Core caps form and multipart upload sizes through
`FormOptions`. The defaults protect against memory exhaustion, but
file-upload features often need deliberate, per-endpoint adjustments
instead of raising every limit globally.

## The Main Limits

`FormOptions` is configured through dependency injection.

```csharp
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 50 * 1024 * 1024; // 50 MB
    options.ValueLengthLimit = 1024 * 1024;              // 1 MB per value
    options.MultipartHeadersLengthLimit = 32 * 1024;     // 32 KB
});
```

Defaults worth knowing: `MultipartBodyLengthLimit` is about 128 MB
(134,217,728 bytes), `ValueLengthLimit` is 4 MB (4,194,304 bytes),
`KeyLengthLimit` is 2,048 characters, and `ValueCountLimit` is 1,024
entries. Exceeding a limit throws `InvalidDataException` while the
form is being read.

## Per-Endpoint Limits

For a single upload endpoint, prefer attributes over global changes.
`RequestSizeLimit` caps the whole request body, and
`RequestFormLimits` overrides individual form options for that action.

```csharp
[HttpPost("upload")]
[RequestSizeLimit(50 * 1024 * 1024)]
[RequestFormLimits(MultipartBodyLengthLimit = 50 * 1024 * 1024)]
public async Task<IActionResult> Upload(IFormFile file)
{
    // save the file
    return Ok();
}
```

In minimal APIs, the same options can be set with
`WithMetadata` or by configuring the endpoint's form options.

## Kestrel and Proxy Limits

Form limits sit on top of server limits. Kestrel's
`MaxRequestBodySize` defaults to about 30 MB (30,000,000 bytes), so a
50 MB form limit has no effect until Kestrel allows it. Reverse
proxies add their own caps too, such as nginx `client_max_body_size`,
which defaults to 1 MB.

```csharp
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 50 * 1024 * 1024;
});
```

## Pitfalls and When to Use

- Raise limits only where needed; large global limits widen the
  denial-of-service surface for every endpoint.
- Check all three layers when uploads fail with 413: proxy, Kestrel,
  then form options.
- Buffered `IFormFile` uploads spill to disk past a threshold; for
  very large files, stream with `MultipartReader` instead.
- Validate file type and scan content separately; size limits say
  nothing about safety.

## Key Takeaways

- `FormOptions` controls multipart and form value sizes.
- Defaults: about 128 MB multipart body, 4 MB per value.
- Prefer per-endpoint `RequestSizeLimit` and `RequestFormLimits`.
- Kestrel (about 30 MB default) and proxies can cap you first.
- Stream large uploads instead of buffering them whole.
