# WebSocket Compression in ASP.NET Core: permessage-deflate

WebSocket messages are often JSON, which compresses well — but WebSocket has no
built-in `Content-Encoding`. Compression comes from the permessage-deflate extension
(RFC 7692). In ASP.NET Core it is off by default, behind a switch deliberately named
`DangerousEnableCompression`.

## How permessage-deflate works

During the handshake, the client offers the extension:

```text
GET /chat HTTP/1.1
Upgrade: websocket
Connection: Upgrade
Sec-WebSocket-Extensions: permessage-deflate; client_max_window_bits
```

If the server agrees, it echoes the extension in the `101 Switching Protocols`
response, possibly with parameters such as `server_no_context_takeover`. After that,
either side may send a message compressed with raw DEFLATE, marked by setting the RSV1
bit on the first frame of the message. Compression is per message (hence the name):
each message is compressed independently, although the DEFLATE sliding window may carry
over between messages — that carry-over is "context takeover".

Typical JSON payloads shrink by 60–80%, so the bandwidth saving is real.

## Enabling it in ASP.NET Core

Compression is opt-in per application, and can also be decided per connection:

```csharp
var app = builder.Build();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30),
    DangerousEnableCompression = true
});

app.Map("/chat", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync(
        new WebSocketAcceptContext
        {
            DangerousEnableCompression = true
        });

    // ... receive/send loop
});
```

`WebSocketOptions` sets the default; `WebSocketAcceptContext` lets you enable it
selectively per connection — for example only on endpoints that never mix secrets with
user-controlled content. SignalR exposes the same switch in its hub options.

## Why "Dangerous": compression oracles

The danger is the same family as the CRIME and BREACH attacks on HTTPS compression.
Compression leaks information through length: if an attacker can get their chosen text
compressed in the same context as a secret (a session token echoed in a message, a CSRF
token, private data), they can guess the secret byte by byte. A correct guess makes the
compressed output slightly shorter, because DEFLATE replaces the repeated sequence with
a back-reference; a wrong guess does not. Repeating this oracle recovers the secret
even though the connection is encrypted with TLS — encryption hides content, not length.

Context takeover makes this worse, because the sliding window retains previous messages:
attacker text in one message can match against a secret sent in an earlier message.
Disabling context takeover (the `*_no_context_takeover` parameters) narrows the oracle
to within a single message, but does not remove it if secrets and attacker input share
a message.

## Memory cost of context takeover

Keeping a DEFLATE window per connection costs memory: the window is up to 32 KB, and
with compressor state the real footprint per connection is larger, on both the send and
receive sides. At 10,000 concurrent connections, 32 KB of window alone is roughly
320 MB. `server_no_context_takeover` trades a little compression ratio for resetting
that state per message, which is often the right call at scale. CPU is the other cost:
compressing many small messages can cost more than the bandwidth it saves, so some
implementations skip compression below a size threshold.

## When to enable it

Enable it when messages are large-ish repetitive text (JSON state sync, telemetry),
bandwidth is scarce, and messages do not mix secrets with attacker-controlled input.
Leave it off when messages are small or already-compressed binary, when the endpoint
echoes tokens alongside user input, or when connection count makes per-connection
memory the binding constraint.

If you enable it, prefer no-context-takeover at scale and treat the decision as a
security review item — which is what the `Dangerous` prefix is telling you.

## Key Takeaways

- permessage-deflate (RFC 7692) compresses each WebSocket message with DEFLATE,
  negotiated in the handshake and flagged with the RSV1 bit.
- ASP.NET Core disables it by default; opt in via
  `WebSocketOptions.DangerousEnableCompression` or per connection with
  `WebSocketAcceptContext`.
- The danger is a CRIME/BREACH-style length oracle when secrets and attacker input are
  compressed together.
- Context takeover improves ratio but costs up to ~32 KB of window per connection and
  widens the oracle across messages.
