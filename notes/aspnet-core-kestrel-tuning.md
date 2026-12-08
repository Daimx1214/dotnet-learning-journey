# Kestrel Tuning

Kestrel is the cross-platform web server built into ASP.NET Core.
By default it is tuned for general use: unlimited concurrent
connections, a 30 MB request body limit, and no keep-alive timeout
pressure. A production service usually needs tighter, deliberate
limits so one slow or abusive client cannot exhaust the server.

## Connection Limits

`MaxConcurrentConnections` caps how many TCP connections Kestrel
accepts at once. When the limit is hit, new connections wait in
the backlog instead of being served. `MaxConcurrentUpgradedConnections`
caps upgraded connections such as WebSockets separately.

```csharp
builder.WebHost.ConfigureKestrel(options =>
{
    // At most 1,000 simultaneous connections; WebSockets get their own cap.
    options.Limits.MaxConcurrentConnections = 1000;
    options.Limits.MaxConcurrentUpgradedConnections = 100;
});
```

Set the limit from capacity planning, not from a guess: a service
handling 200 concurrent requests with a 50 ms average response time
rarely needs more than a few hundred connections. A limit that is
too high is no limit at all; one that is too low turns a traffic
spike into connection refusals.

## Request Body Size

`MaxRequestBodySize` defaults to 30,000,000 bytes (about 28.6 MiB).
It protects the server from a client uploading an unbounded body.
Raise it only for endpoints that genuinely need large uploads, and
prefer a per-endpoint override so the global limit stays low.

```csharp
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 10 * 1024 * 1024; // 10 MiB
});

// A single endpoint that accepts a large file, overriding the default.
app.MapPost("/upload", async (HttpRequest request) => { /* ... */ })
    .DisableRequestSizeLimit();
```

`MinRequestBodyDataRate` and `MinResponseDataRate` (default 240
bytes/second with a 5 second grace period) let Kestrel drop
connections that stall mid-transfer — the classic slowloris defence.

```csharp
options.Limits.MinRequestBodyDataRate = new MinDataRate(
    bytesPerSecond: 240, gracePeriod: TimeSpan.FromSeconds(5));
options.Limits.MinResponseDataRate = new MinDataRate(
    bytesPerSecond: 240, gracePeriod: TimeSpan.FromSeconds(5));
```

## Timeouts

Two timeouts matter most. `KeepAliveTimeout` (default 2 minutes)
controls how long an idle connection is kept open for reuse.
`RequestHeadersTimeout` (default 30 seconds) bounds how long
Kestrel waits for a client to finish sending headers.

```csharp
options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(2);
options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
```

Shortening `KeepAliveTimeout` frees sockets faster on a busy
server, but a value that is too short forces clients to open a new
connection for every request, which costs a TLS handshake each
time. Two minutes is a reasonable middle ground for most APIs.

## HTTP/2 and HTTP/3

Kestrel serves HTTP/1.1 by default. HTTP/2 needs TLS (except on
the in-process test server) and multiplexes many streams over one
connection, so `MaxStreamsPerConnection` (default 100) becomes the
real concurrency control for a single client.

```csharp
options.Listen(IPAddress.Any, 5001, listenOptions =>
{
    listenOptions.UseHttps();
    listenOptions.Protocols = HttpProtocols.Http1AndHttp2;
});

// Per-connection HTTP/2 stream limit, and the size of each stream's
// request headers.
options.Limits.Http2.MaxStreamsPerConnection = 100;
options.Limits.Http2.HeaderTableSize = 4096;
options.Limits.Http2.MaxRequestHeaderFieldSize = 8192;
```

HTTP/3 runs over QUIC (UDP) and is enabled with
`HttpProtocols.Http1AndHttp2AndHttp3` on .NET 7 or later. It
improves lossy-network behaviour, but it needs UDP port 443 open
through every firewall and load balancer in front of the app —
many corporate proxies still block UDP, so verify the path before
enabling it.

## Sockets vs IIS

Kestrel can run standalone (sockets transport, the default) or
behind IIS as a reverse proxy with the ASP.NET Core Module. In the
standalone case Kestrel is the edge server and every setting above
applies directly. Behind IIS, IIS owns the socket: connection
limits, request filtering, and the 30 MB default body limit are
enforced by IIS first, and Kestrel's limits only apply to traffic
that reaches it. In that setup, tune IIS `maxAllowedContentLength`
and `maxConnections` alongside Kestrel, or the outer layer silently
overrides the inner one.

## A Realistic Configuration

Configuration from `appsettings.json` keeps tuning out of code:

```json
{
  "Kestrel": {
    "Limits": {
      "MaxConcurrentConnections": 1000,
      "MaxConcurrentUpgradedConnections": 100,
      "MaxRequestBodySize": 10485760,
      "KeepAliveTimeout": "00:02:00",
      "RequestHeadersTimeout": "00:00:30"
    },
    "Endpoints": {
      "Https": {
        "Url": "https://*:5001",
        "Protocols": "Http1AndHttp2"
      }
    }
  }
}
```

And the code equivalent for anything the JSON schema does not
cover, such as the data-rate floors:

```csharp
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MinRequestBodyDataRate = new MinDataRate(240, TimeSpan.FromSeconds(5));
    options.Limits.MinResponseDataRate = new MinDataRate(240, TimeSpan.FromSeconds(5));
    options.Limits.Http2.MaxStreamsPerConnection = 100;
});
```

## Key Takeaways

- `MaxConcurrentConnections` and `MaxRequestBodySize` (default
  about 28.6 MiB) are the two limits that most directly stop one
  client from exhausting the server.
- `MinRequestBodyDataRate` and `MinResponseDataRate` (240
  bytes/second by default) drop stalled connections and defend
  against slowloris-style attacks.
- `KeepAliveTimeout` (2 minutes) and `RequestHeadersTimeout`
  (30 seconds) bound idle and slow-header connections.
- HTTP/2 multiplexes streams per connection, so
  `MaxStreamsPerConnection` (default 100) is the effective
  per-client limit; HTTP/3 needs UDP 443 open end to end.
- Behind IIS, the IIS limits apply first — tune both layers, or
  the outer one silently wins.
- Put the common limits in `appsettings.json` under `Kestrel`,
  and use `ConfigureKestrel` only for settings the JSON schema
  does not cover.
