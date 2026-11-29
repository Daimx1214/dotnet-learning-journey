# ASP.NET Core WebSockets

SignalR is the usual answer for real-time features, but sometimes you need the raw protocol: a custom binary stream, a subprotocol the client dictates, or a plain socket with no SignalR overhead. ASP.NET Core exposes raw WebSockets directly, and the whole API is one middleware call plus a send/receive loop.

## Enabling WebSockets

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30),
    AllowedOrigins = { "https://app.example.com" }
});

app.Map("/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    await EchoLoop(socket);
});

app.Run();
```

`UseWebSockets` must be registered before the endpoint that accepts the socket. `IsWebSocketRequest` checks for the `Upgrade: websocket` header; without it, return 400 — a plain HTTP client hitting `/ws` should not hang. `KeepAliveInterval` sends ping frames so idle connections survive proxies that drop silent sockets; the default is 2 minutes, 30 seconds is safer behind most load balancers.

## The Send/Receive Loop

A WebSocket is full-duplex: one side can send while the other receives. The standard pattern is a receive loop that echoes or routes each message, with sends happening from the same loop or another task:

```csharp
static async Task EchoLoop(WebSocket socket)
{
    var buffer = new byte[4096];
    while (socket.State == WebSocketState.Open)
    {
        WebSocketReceiveResult result = await socket.ReceiveAsync(
            new ArraySegment<byte>(buffer), CancellationToken.None);

        if (result.MessageType == WebSocketMessageType.Close)
        {
            break;
        }

        // Echo the message back, preserving the message type and EndOfMessage.
        await socket.SendAsync(
            new ArraySegment<byte>(buffer, 0, result.Count),
            result.MessageType,
            result.EndOfMessage,
            CancellationToken.None);
    }
}
```

`ArraySegment<byte>` is a window over the buffer: `new ArraySegment<byte>(buffer, 0, result.Count)` sends exactly the bytes that were received, not the whole 4 KB buffer. `EndOfMessage` matters because a single logical message can arrive in several frames — if it is `false`, keep receiving and appending until a frame arrives with it set to `true`.

## The Close Handshake

A WebSocket close is a handshake, not a hang-up. When the client sends a close frame, the server should answer with its own close frame:

```csharp
if (result.MessageType == WebSocketMessageType.Close)
{
    await socket.CloseAsync(
        WebSocketCloseStatus.NormalClosure,
        "Closing",
        CancellationToken.None);
    break;
}
```

Calling `CloseAsync` after receiving a close frame completes the handshake; the client then sees a clean close instead of an abnormal one. `Abort()` exists for the ungraceful path — it tears the connection down immediately without a handshake. Always dispose the socket (the `using var` above) so the underlying connection is released even if the loop throws.

## Subprotocols

During the handshake the client can offer subprotocols (`Sec-WebSocket-Protocol`), and the server picks one:

```csharp
using var socket = await context.WebSockets.AcceptWebSocketAsync("chat-v1");
```

The negotiated subprotocol is available as `socket.SubProtocol`. If the client offers `chat-v1` and `chat-v2` and the server accepts `chat-v1`, that is the version both sides speak. If no offered subprotocol matches, the handshake fails — negotiate the version explicitly rather than sniffing message contents.

## Sending from Elsewhere and Concurrency

One receive and one send may run concurrently, but two concurrent sends on the same socket are not safe — the frames can interleave. Guard sends with a lock or a `SemaphoreSlim`, or funnel all outbound messages through a single `Channel<T>` consumed by one writer task:

```csharp
private static readonly SemaphoreSlim _sendLock = new(1, 1);

async Task SendSafe(WebSocket socket, string message)
{
    var bytes = Encoding.UTF8.GetBytes(message);
    await _sendLock.WaitAsync();
    try
    {
        await socket.SendAsync(new ArraySegment<byte>(bytes),
            WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);
    }
    finally
    {
        _sendLock.Release();
    }
}
```

A `Channel<string>` per connection is the cleaner production shape: producers write to the channel, one loop reads it and sends. It also gives you backpressure for free — a slow client does not block your producers.

## When to Use WebSockets vs SignalR

| | Raw WebSockets | SignalR |
|---|---|---|
| Protocol | Just the socket | Hubs, groups, typed clients, auto-reconnect |
| Fallbacks | None — browser must support WS | Server-Sent Events, long polling |
| Scaling | You build it | Backplane (Redis/Azure SignalR) built in |
| Client | Any WS client | SignalR client libraries |

Use raw WebSockets when the client speaks a custom subprotocol, when you need binary frames with no framing overhead, or when SignalR's client library is unavailable. Use SignalR for chat, notifications, live dashboards, and anything where reconnects, groups, and scaling matter — it is WebSockets plus the problems you would otherwise have to solve yourself.

## Key Takeaways

- `UseWebSockets` plus `AcceptWebSocketAsync` is the whole setup; check `IsWebSocketRequest` first and return 400 otherwise.
- The receive loop uses `ArraySegment<byte>` windows and must honour `EndOfMessage` for multi-frame messages.
- Closing is a handshake: answer a close frame with `CloseAsync`, and dispose the socket.
- Never send concurrently from two tasks — serialize sends with a lock or a per-connection `Channel<T>`.
- Pick raw WebSockets for custom subprotocols and binary streams; pick SignalR when you need groups, reconnects, and scaling.
