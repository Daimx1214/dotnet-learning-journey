# ASP.NET Core Status Code Pages

By default, an ASP.NET Core response with an error status code and no body — a 404 from an unmatched route, for example — is sent empty, and the browser shows its own bare error page. `UseStatusCodePages` middleware intercepts empty-body error responses and fills them in, with several strategies.

## The Basic Variants

```csharp
var app = builder.Build();

// Plain-text body: "Status Code: 404; Not Found"
app.UseStatusCodePages();

// Re-execute the pipeline against an error path (keeps original status code)
app.UseStatusCodePagesWithReExecute("/Error/{0}");

// Redirect to an error path (client sees a 302, then a 200)
app.UseStatusCodePagesWithRedirects("/Error/{0}");
```

The `{0}` placeholder is replaced with the status code, so `/Error/404` can render a friendly page. Re-execute is usually preferred for browser apps: the URL in the address bar stays the original one and the response keeps its 404 status, which matters for SEO and correctness. Redirects change both, turning a 404 into a 302 followed by a 200 unless your error page re-sets the status.

## Custom Handler

For full control, pass a handler delegate. This is how you return JSON problem details for APIs while still serving HTML to browsers:

```csharp
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    response.ContentType = "application/problem+json";

    await response.WriteAsJsonAsync(new
    {
        title = "Request failed",
        status = response.StatusCode,
    });
});
```

There is also an overload taking a content type and format string, such as `UseStatusCodePages("text/plain", "Error: {0}")`, for simple cases.

## Ordering in the Pipeline

Register it early, before the middleware whose responses it should decorate:

```csharp
app.UseStatusCodePagesWithReExecute("/Error/{0}");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
```

It only acts on responses that have an error status code (400-599) and an empty body at the point it unwinds. If an endpoint already wrote a body — a controller returning `NotFound("no such user")`, or `Results.Problem(...)` — the middleware leaves it alone. That is usually what you want: deliberate error bodies win, accidental empty ones get filled.

Note the interaction with `UseExceptionHandler`: that middleware handles unhandled exceptions (500s), while status code pages handle error statuses that were produced normally. Production apps typically register both.

## API Versus Browser Behaviour

For a pure JSON API, friendly HTML error pages are wrong; clients expect a machine-readable body and the real status code. Options:

- Skip `UseStatusCodePages` entirely and always return problem details from endpoints (`Results.Problem`, `ProblemDetails` services).
- Use the custom-handler overload to emit `application/problem+json`.
- Apply re-execute only to browser routes by branching with `UseWhen` on the request path or `Accept` header.

Returning a redirected HTML page to an API client that asked for JSON is a classic bug: the client follows the redirect, gets 200 HTML, and tries to parse it as data.

## Pitfalls

- Re-execute runs the pipeline again; make sure the error path itself cannot 404, or you get an empty response anyway (the middleware guards against infinite loops, but the result is a bare error).
- The original request path is available via `IStatusCodeReExecuteFeature` when you need to log or display what was actually requested.
- Status code pages do nothing for responses that already started streaming; once headers/body are sent, the status cannot be decorated.
- In Development, `UseDeveloperExceptionPage` covers exceptions; status code pages still handle plain 404s, so registering both is fine.

## Key Takeaways

- `UseStatusCodePages` fills empty-body error responses (400-599).
- Re-execute preserves URL and status code; redirects change both.
- A custom handler can emit problem-details JSON for APIs.
- Register it early; it never overwrites a body an endpoint already wrote.
- Pair with `UseExceptionHandler`, which covers unhandled exceptions instead.
