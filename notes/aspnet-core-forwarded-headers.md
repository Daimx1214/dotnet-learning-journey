# Forwarded Headers in ASP.NET Core

When an ASP.NET Core app runs behind a reverse proxy or load
balancer, the app sees the proxy's connection, not the client's. The
original scheme, host, and client IP arrive in `X-Forwarded-For`,
`X-Forwarded-Proto`, and `X-Forwarded-Host` headers, and the
Forwarded Headers Middleware copies them onto the request.

## Why It Matters

Without the middleware, `Request.Scheme` says `http` even though the
client used HTTPS, `Request.Host` shows an internal name, and
`RemoteIpAddress` is the proxy. That breaks absolute URL generation,
HTTPS redirects, secure cookie decisions, and IP-based logging or
rate limiting.

## Enabling the Middleware

Register the options and add the middleware early in the pipeline,
before anything that reads the scheme, host, or remote IP.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.MapGet("/", (HttpContext ctx) => new
{
    Scheme = ctx.Request.Scheme,
    Host = ctx.Request.Host.Value,
    ClientIp = ctx.Connection.RemoteIpAddress?.ToString(),
});
app.Run();
```

## Trust Boundaries

By default the middleware only trusts proxies on the loopback
address. In containers or cloud deployments the proxy usually has a
different IP, so its address or network must be added explicitly
through `KnownProxies` or `KnownNetworks`; otherwise the headers are
ignored.

```csharp
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
    options.KnownProxies.Add(IPAddress.Parse("10.0.0.5"));
});
```

Clearing the known lists entirely and trusting every sender is only
acceptable when the app is reachable exclusively through the proxy.

## Multiple Proxies and Forward Limit

Each proxy appends to `X-Forwarded-For`, producing a chain. The
`ForwardLimit` option (default 1) controls how many entries the
middleware consumes from the end of the chain; raise it when several
trusted proxies sit in front of the app.

## Pitfalls and When to Use

- Never trust forwarded headers from arbitrary clients: anyone can
  spoof `X-Forwarded-For`, so restrict trust to your proxy.
- Place `UseForwardedHeaders` before authentication, HTTPS
  redirection, and anything generating absolute URLs.
- If redirects loop or URLs come out as `http`, check that the proxy
  actually sends `X-Forwarded-Proto` and that its IP is trusted.
- Some proxies send the RFC 7239 `Forwarded` header instead; the
  middleware does not process it, so configure the proxy to send the
  `X-Forwarded-*` family.
- In Azure App Service and similar hosts, part of this is handled for
  you; verify behaviour instead of assuming.

## Key Takeaways

- Reverse proxies hide the real scheme, host, and client IP.
- `UseForwardedHeaders` restores them from `X-Forwarded-*` headers.
- Only loopback proxies are trusted by default.
- Add proxy IPs to `KnownProxies` or networks to `KnownNetworks`.
- Trusting all senders enables header spoofing; avoid it.
