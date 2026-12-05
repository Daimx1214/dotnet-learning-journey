# SocketsHttpHandler Deep Dive

`SocketsHttpHandler` is the handler underneath every `HttpClient` on
modern .NET. It owns the TCP connections, the connection pool, TLS, and
DNS — and its defaults are tuned for a world where the server you call
never changes address. When that assumption breaks (rolling deploys,
blue-green switches, a load balancer moving), the defaults bite. This note
covers what the handler actually does and which knobs to turn.

## The Connection Pool

`SocketsHttpHandler` keeps a pool of open connections per (scheme, host,
port) — actually per endpoint, after DNS resolution. A second request to
the same host reuses an idle connection instead of paying for a new TCP
handshake plus TLS negotiation, which typically saves tens of milliseconds
per request.

```csharp
var handler = new SocketsHttpHandler
{
    // How long a connection may sit idle in the pool before being closed
    PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),

    // Upper bound on connections to a single server (default: unlimited)
    MaxConnectionsPerServer = 100,
};

var client = new HttpClient(handler);
```

`MaxConnectionsPerServer` defaults to `int.MaxValue` — effectively
unlimited. That sounds generous until a burst of parallel requests opens
hundreds of sockets to one host and the server (or a firewall) starts
refusing connections. A deliberate cap plus retry logic is safer than
relying on the unlimited default.

## PooledConnectionLifetime: The DNS Refresh Knob

This is the setting that matters most in production. A pooled connection
is only retired when it exceeds `PooledConnectionLifetime` — and DNS is
only re-resolved when a *new* connection is opened. With the default
(infinite lifetime), a long-lived `HttpClient` can keep talking to an IP
address that no longer exists, forever.

```csharp
var handler = new SocketsHttpHandler
{
    // Retire pooled connections after 5 minutes, forcing fresh DNS lookups
    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
};
```

The well-known failure mode: a service moves to a new IP (deploy, failover,
scaling event), your app's pooled connection still points at the old IP,
and requests fail with connection errors until the process restarts. The
fix is a finite lifetime. Common values are 2–5 minutes. Note that
`HttpClientFactory` sets this to **2 minutes** for the clients it creates —
if you use `IHttpClientFactory` (and you should), you already have this
protection, but only if you actually resolve clients through the factory.

```csharp
// The factory way — 2-minute pooled connection lifetime is built in
builder.Services.AddHttpClient("catalog", client =>
{
    client.BaseAddress = new Uri("https://catalog.example.com");
});
```

## Handler Lifetime and DNS, Together

Three lifetimes interact, and confusing them is the classic mistake:

| Lifetime | What it controls | Default |
|---|---|---|
| `SocketsHttpHandler.PooledConnectionLifetime` | Max age of one pooled connection (drives DNS re-resolution) | Infinite |
| `HttpClientFactory` handler lifetime (`SetHandlerLifetime`) | How long the factory reuses one handler instance | 2 minutes |
| `HttpClient.Timeout` | Max time for a single request | 100 seconds |

`SetHandlerLifetime` rotates the *whole handler* (and therefore the whole
pool) on a timer; `PooledConnectionLifetime` retires individual
connections. Both cause fresh DNS lookups. For most apps the factory
defaults are fine — the danger is a hand-rolled `static HttpClient` with a
default handler, which has *neither* rotation mechanism.

## Other Settings Worth Knowing

```csharp
var handler = new SocketsHttpHandler
{
    // Let the handler follow redirects itself (default true, max 50)
    AllowAutoRedirect = true,
    MaxAutomaticRedirections = 10,

    // Decompress gzip/br/deflate automatically when the server sends them
    AutomaticDecompression = DecompressionMethods.All,

    // Fail fast instead of hanging on a dead peer
    ConnectTimeout = TimeSpan.FromSeconds(5),

    // Keep-alive pings keep idle pooled connections alive through NAT/firewalls
    KeepAlivePingPolicy = HttpKeepAlivePingPolicy.WithActiveRequests,
    KeepAlivePingDelay = TimeSpan.FromSeconds(30),
    KeepAlivePingTimeout = TimeSpan.FromSeconds(10),

    // TLS: require a modern version when the server supports it
    SslOptions = new SslClientAuthenticationOptions
    {
        EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
    },
};
```

`ConnectTimeout` deserves attention: the default is *infinite*, so a
request to a black-holed IP can hang until `HttpClient.Timeout` (100 s)
kills it. A 5-second connect timeout fails fast and lets retry logic take
over. `KeepAlivePingPolicy.WithActiveRequests` sends HTTP/2 PING frames
while requests are in flight, which keeps load balancers and NATs from
dropping idle-looking connections mid-stream.

## Worked Example: DNS Change, With and Without a Lifetime

A service `api.example.com` resolves to `10.0.0.1`. At 12:00 it moves to
`10.0.0.2` (new deployment, old IP withdrawn).

**Case A — default handler, infinite lifetime.** Your app opened a pooled
connection at 11:55. At 12:05 it reuses that connection — still aimed at
`10.0.0.1`. Requests fail (connection refused / timeout) until the
process restarts or the connection happens to die on its own. Outage
duration: unbounded.

**Case B — `PooledConnectionLifetime = 5 minutes`.** The 11:55 connection
is retired at 12:00 at the latest (age 5 minutes). The next request opens
a fresh connection, DNS resolves to `10.0.0.2`, and traffic flows. Worst
case, requests fail only for the overlap window — at most the remaining
lifetime of the oldest pooled connection, here under 5 minutes — and
usually far less, since each new request after 12:00 resolves fresh DNS.

The arithmetic is the point: the maximum staleness of your DNS view is
exactly `PooledConnectionLifetime`, so pick a value you can live with as
an outage window.

## Key Takeaways

- `SocketsHttpHandler` owns the connection pool; reuse saves a TCP + TLS
  handshake on every request after the first.
- The default `PooledConnectionLifetime` is infinite, so a long-lived
  `HttpClient` can pin itself to a dead IP forever — set it to 2–5
  minutes, or use `HttpClientFactory`, which defaults to 2 minutes.
- `MaxConnectionsPerServer` defaults to unlimited; cap it deliberately
  before a traffic burst opens hundreds of sockets.
- `ConnectTimeout` also defaults to infinite — set it (e.g. 5 s) so a
  dead peer fails fast instead of hanging until the 100 s request
  timeout.
- Keep-alive pings protect long-lived HTTP/2 connections from being
  dropped by load balancers and NATs.
- Never share one `SocketsHttpHandler` across unrelated `HttpClient`
  instances with different settings — one handler, one configuration.
