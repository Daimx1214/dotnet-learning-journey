# HTTP/3 and QUIC in ASP.NET Core

HTTP/3 is the third major version of HTTP, and it runs on QUIC instead of TCP. QUIC is a transport protocol built on UDP that folds in the features HTTP/2 previously needed TLS and TCP for: encryption, multiplexing, and loss recovery. ASP.NET Core supports HTTP/3 in Kestrel, and using it is mostly a configuration change.

## Why QUIC Is Different

TCP's biggest weakness for HTTP is **head-of-line blocking**: a single lost packet stalls every stream on the connection until it is retransmitted. QUIC gives each stream its own flow control, so a lost packet delays only the stream it belongs to. QUIC also combines the transport and cryptographic handshakes, which enables **0-RTT** connection resumption: a returning client can send data immediately, without waiting for a handshake round trip. QUIC additionally has loss recovery built into the protocol, and because connections are identified by a connection ID rather than an IP and port, a client can move between networks (Wi-Fi to mobile data) without dropping the connection.

| Feature | TCP + TLS 1.3 (HTTP/2) | QUIC (HTTP/3) |
| --- | --- | --- |
| Transport | TCP | UDP |
| Handshake | TCP + TLS, 1 RTT minimum | Combined, 0-RTT resumption |
| Head-of-line blocking | Connection-wide | Per-stream only |
| Connection migration | No, tied to IP/port | Yes, connection ID survives network changes |
| Loss recovery | TCP retransmission | Built into QUIC |

## Enabling HTTP/3 in Kestrel

Kestrel serves HTTP/3 when the endpoint is configured for it. The `ListenOptions.Protocols` property controls which versions an endpoint speaks, and `UseQuic()` selects the QUIC transport:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5001, listenOptions =>
    {
        listenOptions.UseHttps();
        listenOptions.Protocols = HttpProtocols.Http1AndHttp2AndHttp3;
        listenOptions.UseQuic();
    });
});

var app = builder.Build();
app.MapGet("/", () => "Hello over HTTP/3!");
app.Run();
```

Notes on this configuration:

- HTTP/3 requires HTTPS; there is no plaintext HTTP/3.
- `UseQuic()` is required even when `Http3` is in the protocols list, because it switches the transport from TCP to UDP/QUIC.
- `ListenAnyIP` binds both IPv4 and IPv6; QUIC needs UDP reachable on the chosen port, so check firewalls and load balancers — many only forward TCP by default.
- A single endpoint can serve HTTP/1.1, HTTP/2, and HTTP/3 together, so old clients keep working.

## Platform Requirements

QUIC support depends on the operating system and the QUIC library:

- **Windows:** Windows 11 or Windows Server 2022 and later, using MsQuic built into the OS.
- **Linux:** a distribution with `libmsquic` available. On many distributions you install the Microsoft package (`libmsquic`) separately; without it, Kestrel logs that QUIC is unavailable and falls back to HTTP/1.1 and HTTP/2.
- **macOS:** supported for development through the bundled MsQuic library.

If the platform cannot provide QUIC, Kestrel does not fail startup: it logs a warning and serves HTTP/1.1 and HTTP/2 on the TCP endpoints. Always verify in the logs which protocols are actually active rather than assuming the configuration took effect.

## Using HTTP/3 from HttpClient

`HttpClient` can request HTTP/3 explicitly, or let the server negotiate it:

```csharp
using var handler = new SocketsHttpHandler
{
    // Allow the client to negotiate up to HTTP/3.
    EnableMultipleHttp2Connections = true
};

using var client = new HttpClient(handler)
{
    DefaultRequestVersion = HttpVersion.Version30,
    DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower
};

var response = await client.GetAsync("https://example.com/api/values");
Console.WriteLine($"Served over HTTP/{response.Version}");
```

`HttpVersionPolicy.RequestVersionOrLower` means "prefer HTTP/3, fall back to HTTP/2 or HTTP/1.1 if the server does not support it", which is the safe default for real clients. `RequestVersionExact` would fail outright against an HTTP/2-only server, so avoid it outside of tests.

## When HTTP/3 Helps Most

HTTP/3 shines on **lossy and mobile networks**: packet loss on a mobile connection stalls HTTP/2 badly because of head-of-line blocking, while HTTP/3 isolates the loss to one stream. It also helps clients that change networks frequently, because connection migration keeps downloads and streams alive across a Wi-Fi to cellular switch. On a clean, low-loss datacentre network, the difference between HTTP/2 and HTTP/3 is small — the win is robustness under bad conditions, not raw throughput.

## Verifying HTTP/3 Is Actually in Use

Configuration alone does not prove HTTP/3 is serving traffic. Check it from the client side. The first command asks curl to negotiate HTTP/3 and shows the version in use; the second checks for the `Alt-Svc` header over a plain HTTP/2 connection:

```bash
curl --http3 -v https://localhost:5001/ 2>&1 | grep -i "using http3\|HTTP/3"

curl -v https://localhost:5001/ 2>&1 | grep -i "alt-svc"
```

In a browser, open DevTools, go to the Network tab, right-click the column headers, enable the **Protocol** column, and reload the page: requests served over HTTP/3 show `h3`. If they show `h2`, the browser either did not see the `Alt-Svc` header or could not reach the UDP port.

Common reasons HTTP/3 silently does not engage:

- The firewall or cloud security group allows TCP 5001 but blocks UDP 5001. QUIC needs UDP.
- The reverse proxy in front of Kestrel does not forward UDP or does not advertise `Alt-Svc`.
- `libmsquic` is missing on Linux, so Kestrel falls back to HTTP/1.1 and HTTP/2 and logs a warning at startup.
- The client is behind a corporate proxy that strips UDP traffic entirely.

When in doubt, read the Kestrel startup logs: they list the endpoints and the protocols each one is serving.

## Alt-Svc Advertisement

Clients discover HTTP/3 through the `Alt-Svc` response header. When Kestrel serves HTTP/3, it advertises the endpoint automatically, so a browser that first connects over HTTP/2 learns that HTTP/3 is available and upgrades subsequent connections:

```http
HTTP/2 200 OK
alt-svc: h3=":5001"; ma=86400
```

The `ma` value is the header's lifetime in seconds (here one day). You generally do not need to set this header yourself; Kestrel handles it when HTTP/3 is enabled. If a reverse proxy sits in front of Kestrel, the proxy must advertise `Alt-Svc` and forward UDP traffic, or clients will never discover HTTP/3.

## Key Takeaways

- HTTP/3 runs on QUIC over UDP, removing TCP head-of-line blocking and enabling 0-RTT resumption and connection migration.
- Enable it in Kestrel with `ListenOptions.Protocols = HttpProtocols.Http1AndHttp2AndHttp3` plus `UseQuic()` on an HTTPS endpoint.
- HTTP/3 requires Windows 11 / Server 2022+ or Linux with `libmsquic`; without QUIC support Kestrel logs a warning and falls back gracefully.
- `HttpClient` opts into HTTP/3 with `DefaultRequestVersion = HttpVersion.Version30` and `HttpVersionPolicy.RequestVersionOrLower` for safe fallback.
- The biggest wins are on lossy and mobile networks; on clean datacentre networks the difference from HTTP/2 is small.
- Kestrel advertises HTTP/3 via the `Alt-Svc` header automatically; reverse proxies must forward UDP traffic for clients to discover it.
