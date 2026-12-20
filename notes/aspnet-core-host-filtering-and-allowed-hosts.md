# Host Filtering and AllowedHosts in ASP.NET Core

Every HTTP request carries a `Host` header supplied by the client, and your
application should not blindly trust it. ASP.NET Core ships host filtering
middleware that rejects requests whose `Host` header is not on an allow-list
you configure. It is enabled by default in the web host, and the
`AllowedHosts` setting controls it.

## Why the Host Header Is Dangerous

Applications routinely build absolute URLs from the incoming request — most
sensitively in password-reset and email-confirmation links:

```csharp
var link = Url.Action("ResetPassword", "Account",
    new { token }, protocol: Request.Scheme, host: Request.Host.Value);
```

If an attacker can make your app generate such a link with a `Host` header
of `evil.example` and get it emailed to a victim, the victim clicks a link
to the attacker's site carrying a valid reset token. This is host header
injection, also called password-reset poisoning. Variants poison caches
(shared caches store the response under the attacker's host) or bypass
virtual-host routing in multi-tenant apps.

The defence is to only serve requests for hostnames you actually own, and
to treat anything else as an error before your code ever sees it.

## Configuring AllowedHosts

The allow-list lives in configuration, typically `appsettings.json`:

```json
{
  "AllowedHosts": "example.com;www.example.com"
}
```

Details worth knowing:

- Values are semicolon-separated hostnames, without scheme or port.
- Matching is case-insensitive, and the port in the `Host` header is ignored
  unless you include one in the pattern.
- A leading `*.` matches subdomains: `*.example.com` matches
  `api.example.com` and `a.b.example.com`, but not the bare `example.com`
  itself — list both if you need both.
- `*` allows every host, which disables the protection. That is the default
  in the project templates (`"AllowedHosts": "*"`), so production apps
  should replace it with real hostnames.

Requests with a disallowed host get a `400 Bad Request` response and never
reach your endpoints.

## How It Fits in the Pipeline

Host filtering is added automatically by `WebApplication.CreateBuilder` /
the generic host, but you can configure it explicitly:

```csharp
builder.Services.Configure<HostFilteringOptions>(options =>
{
    options.AllowedHosts = new[] { "example.com", "*.example.com" };
    options.AllowEmptyHosts = false;
});
```

`AllowEmptyHosts` controls requests with no `Host` header at all (possible
with HTTP/1.0); leaving it `false` is the safer default.

Two interactions to remember:

- **Reverse proxies:** if a proxy terminates TLS and forwards requests, the
  `Host` header your app sees is whatever the proxy sends. Combine host
  filtering with forwarded-headers middleware configured to trust only your
  proxy, so an attacker cannot spoof `X-Forwarded-Host` either.
- **Health checks and internal traffic:** load balancer probes often use an
  IP address or internal hostname as `Host`. If probes start failing with
  400s after tightening `AllowedHosts`, add the probe hostname or route
  health checks on a separate listener.

## Defence in Depth

Host filtering is one layer. For sensitive links, an even stronger habit is
to build absolute URLs from a configured canonical base URL rather than from
the request at all. Then even a misconfigured allow-list cannot poison a
reset email. Use the request host for convenience links; use configuration
for security-critical ones.

## Key Takeaways

- The `Host` header is attacker-controlled; trusting it in generated links
  enables password-reset poisoning and cache poisoning.
- `AllowedHosts` in configuration is the allow-list; the template default
  `*` disables protection and should be tightened in production.
- `*.example.com` matches subdomains but not the bare domain; disallowed
  hosts receive `400 Bad Request`.
- Behind a proxy, pair host filtering with trusted forwarded-headers
  configuration, and build security-critical URLs from config, not requests.
