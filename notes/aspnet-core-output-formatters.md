# Output Formatters in ASP.NET Core

In MVC/Web API, an output formatter turns the object returned by an
action into the response body. ASP.NET Core picks one through
**content negotiation**: it matches the request's `Accept` header
against each formatter's supported media types.

## Built-in formatters

- `SystemTextJsonOutputFormatter` — `application/json` (default).
- `StringOutputFormatter` — `text/plain` for `string` results.
- `StreamOutputFormatter` — raw bytes for `Stream` results.
- XML formatters are opt-in via `AddXmlSerializerFormatters()` or
  `AddXmlDataContractSerializerFormatters()`.

## Content negotiation example

```http
GET /api/products/5 HTTP/1.1
Accept: application/xml
```

If the XML formatter is registered, the same action returns XML;
with `Accept: application/json` it returns JSON. The action code does
not change:

```csharp
[HttpGet("{id}")]
public ActionResult<Product> Get(int id) => _repo.Find(id);
```

If no formatter can satisfy `Accept` and
`MvcOptions.ReturnHttpNotAcceptable` is `true`, the result is
`406 Not Acceptable`. By default it is `false`, and the first
formatter that can write the type is used instead.

## Registering a custom formatter

```csharp
public class CsvOutputFormatter : TextOutputFormatter
{
    public CsvOutputFormatter()
    {
        SupportedMediaTypes.Add("text/csv");
        SupportedEncodings.Add(Encoding.UTF8);
    }

    protected override bool CanWriteType(Type? type) =>
        type is not null &&
        typeof(IEnumerable).IsAssignableFrom(type);

    public override async Task WriteResponseBodyAsync(
        OutputFormatterWriteContext context, Encoding selectedEncoding)
    {
        var rows = (IEnumerable)context.Object!;
        var writer = context.HttpContext.Response.BodyWriter;
        // ... serialise rows as CSV lines into the writer ...
        await writer.FlushAsync();
    }
}
```

Registration order matters: formatters are tried in order.

```csharp
builder.Services.AddControllers(options =>
{
    options.OutputFormatters.Insert(0, new CsvOutputFormatter());
});
```

## Format filter: forcing a format by URL

With `[FormatFilter]` on a controller, a route like
`GET /api/products/5.xml` selects the formatter whose media type maps
to the `xml` extension, overriding the `Accept` header. This is handy
for clients that cannot set headers.

## Worked example

Formatters registered: JSON, XML. Requests to the same endpoint:

| Accept header | Result |
|---------------|--------|
| `application/json` | JSON body, `Content-Type: application/json` |
| `application/xml` | XML body, `Content-Type: application/xml` |
| `text/csv` (ReturnHttpNotAcceptable = true) | 406 |
| `text/csv` (default) | JSON (first usable formatter) |
| *(none)* | JSON |

## Pitfalls

- Returning `IActionResult` with `Json(...)` bypasses negotiation.
- Minimal APIs do not use MVC output formatters; they use their own
  result/serialisation pipeline.
- A formatter that buffers the whole body hurts large responses;
  write to `Response.BodyWriter` incrementally.
- `CanWriteType` returning `true` too broadly can hijack unrelated
  endpoints; scope it to your DTO types.

## Key Takeaways

- Output formatters serialise action results per `Accept` header.
- JSON is built in; XML and custom formats are opt-in.
- `ReturnHttpNotAcceptable` turns mismatches into 406 responses.
- Registration order decides ties during negotiation.
