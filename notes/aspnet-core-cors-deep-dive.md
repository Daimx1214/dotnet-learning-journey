# ASP.NET Core CORS — Deep Dive

CORS (Cross-Origin Resource Sharing) is a browser rule, not a server firewall. A browser blocks a web page from calling an API on a different origin unless the API explicitly allows it with CORS headers. The server still receives and processes the request; the browser decides whether the page may see the response.

## Same-Origin Rule

Two URLs share an origin only if scheme, host, and port all match: `https://app.example.com` and `https://api.example.com` are different origins, and so are `http://localhost:3000` and `http://localhost:5000`. A fetch from a page on one origin to an API on another is a cross-origin request and needs CORS headers to succeed.

## Defining a Policy

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("WebApp", policy =>
    {
        policy.WithOrigins("https://app.example.com")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});
```

`WithOrigins` lists exact allowed origins. `AllowAnyHeader` / `AllowAnyMethod` open up headers and verbs; keep them as narrow as the client actually needs. `AllowCredentials` permits cookies and authorization headers to be sent cross-origin — and it changes the rules below.

## Named vs Default Policy

```csharp
// Default policy: applied when UseCors() is called with no name.
options.AddDefaultPolicy(policy =>
    policy.WithOrigins("https://app.example.com").AllowAnyMethod().AllowAnyHeader());

// Named policy: applied explicitly.
app.UseCors("WebApp");
```

A default policy and named policies can coexist. Per-endpoint overrides win over the middleware-level policy:

```csharp
app.MapGet("/public", () => "ok").RequireCors("PublicPolicy");
app.MapGet("/private", () => "ok").RequireCors("WebApp");
```

`RequireCors` on an endpoint applies that policy to just that endpoint. Endpoints without `RequireCors` use the middleware-level policy, and endpoints in an app with no `UseCors` at all get no CORS headers.

## Middleware Order: Where UseCors Goes

CORS middleware must run after routing (so it knows which endpoint is targeted) and before authorization and endpoint execution:

```csharp
app.UseRouting();
app.UseCors("WebApp");       // after routing, before auth
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
```

Placing `UseCors` after `UseAuthorization` means preflight requests get a 401/403 before CORS headers are added, and the browser reports a CORS error instead of the real auth failure — a very confusing misdiagnosis. Placing it before `UseRouting` means endpoint-specific `RequireCors` policies are ignored.

## Preflight Requests

For non-simple requests (custom headers, `Content-Type: application/json`, methods like `PUT`/`DELETE`), the browser first sends an `OPTIONS` request with `Origin`, `Access-Control-Request-Method`, and `Access-Control-Request-Headers`. The server must answer with `Access-Control-Allow-Origin`, `Access-Control-Allow-Methods`, and `Access-Control-Allow-Headers`. ASP.NET Core handles this automatically when `UseCors` is in the pipeline — you do not write an OPTIONS handler yourself. Preflight responses are cached by the browser for the duration of `Access-Control-Max-Age` (set with `SetPreflightMaxAge`).

## The Credentials + Wildcard Trap

This combination is rejected by the framework, and for good reason:

```csharp
policy.AllowAnyOrigin().AllowCredentials(); // throws at runtime
```

`AllowAnyOrigin` with credentials would let any website make authenticated requests to your API — a CSRF-grade hole. The browser would refuse it anyway: a wildcard `Access-Control-Allow-Origin: *` is invalid when credentials are involved. The correct form is explicit origins plus `AllowCredentials`, or `SetIsOriginAllowed(_ => true)` with `AllowCredentials`, which echoes the request origin back instead of using `*`.

```csharp
policy.SetIsOriginAllowed(origin => new Uri(origin).Host.EndsWith(".example.com"))
      .AllowCredentials();
```

## Worked Example: Local Dev vs Production

```csharp
if (builder.Environment.IsDevelopment())
{
    // Vite dev server on a different port is a different origin.
    options.AddPolicy("Dev", p => p.WithOrigins("http://localhost:5173")
        .AllowAnyHeader().AllowAnyMethod().AllowCredentials());
}
else
{
    options.AddPolicy("WebApp", p => p.WithOrigins("https://app.example.com")
        .AllowAnyHeader().AllowAnyMethod().AllowCredentials());
}
```

The dev policy must be tightened before going live — `AllowAnyOrigin` in development has a habit of shipping to production.

## Key Takeaways

- CORS is enforced by the browser, not the server; the API still runs the request either way.
- `UseCors` goes after `UseRouting` and before `UseAuthentication`/`UseAuthorization`.
- `AllowAnyOrigin` combined with `AllowCredentials` is invalid and throws — list origins explicitly.
- Preflight `OPTIONS` requests are answered automatically by the CORS middleware; do not hand-roll them.
- Per-endpoint `RequireCors` overrides the middleware-level policy for that endpoint.
