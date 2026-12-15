# Exception Handling Middleware in ASP.NET Core

An unhandled exception in production must become a clean, consistent error
response — never a stack trace. ASP.NET Core gives you
`UseExceptionHandler`, and since .NET 8 a composable `IExceptionHandler`
chain plus built-in ProblemDetails (RFC 9457) support.

## The Modern Setup (.NET 8+)

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();
app.UseExceptionHandler();          // no path: uses registered handlers
app.MapGet("/boom", () => { throw new InvalidOperationException("db down"); });
app.Run();
```

`AddProblemDetails` makes error responses use the standard
`application/problem+json` shape. `UseExceptionHandler()` with no arguments
runs the registered `IExceptionHandler` services in registration order.

## Writing an IExceptionHandler

```csharp
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        logger.LogError(exception, "Unhandled exception");
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = 500,
                Title = "An unexpected error occurred.",
                Instance = context.Request.Path
            }
        });
        // Returning false would pass to the next registered handler.
    }
}
```

Returning `false` lets the next registered handler try; if none handles it,
the exception propagates. Register specific handlers first (e.g. one mapping
`NotFoundException` to 404) and a catch-all last.

## Handler vs Re-Execute Path

The older form, `app.UseExceptionHandler("/error")`, re-executes the request
against another endpoint (an error page or controller action), preserving
the original exception in `IExceptionHandlerPathFeature`. That suits
server-rendered MVC/Razor apps with a friendly error page. The
`IExceptionHandler` form suits APIs: no second routing pass, full control
of the response, and easy unit testing of the handler class.

## What the Client Sees

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An unexpected error occurred.",
  "status": 500,
  "instance": "/boom"
}
```

A stable shape clients can parse, with a correlation ID added if you include
one — and no internal details.

## Pitfalls

- **Order matters:** `UseExceptionHandler` must be registered early (first
  in the pipeline) so it wraps everything downstream. Middleware added
  before it is not protected by it.
- **Leaking details:** exception messages, stack traces, SQL, and file paths
  help attackers. Log the full exception server-side; return a generic
  title. `UseDeveloperExceptionPage` is for Development only.
- **Response already started:** once bytes are sent (streaming), the status
  code cannot be changed; the middleware rethrows in that case. Avoid
  writing partial responses before work that can fail.
- **Catching everything yourself** in each endpoint duplicates this logic;
  throw domain exceptions and map them centrally instead.

## Key Takeaways

- `AddProblemDetails()` + `AddExceptionHandler<T>()` + `UseExceptionHandler()`
  is the .NET 8 pattern for APIs.
- Handlers chain via `TryHandleAsync` returning true/false; specific first,
  catch-all last.
- Put it first in the pipeline, log fully, return generically.
