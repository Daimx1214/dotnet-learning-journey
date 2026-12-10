# WebSocket Client in C# with ClientWebSocket

WebSockets give a persistent, full-duplex connection over a single TCP
socket: after an HTTP upgrade handshake, both sides can send messages at any
time without request/response overhead. `System.Net.WebSockets.ClientWebSocket`
is the built-in client in .NET — no external package is needed.

## Connecting

```csharp
using System.Net.WebSockets;
using System.Text;

using var socket = new ClientWebSocket();
socket.Options.SetRequestHeader("Authorization", "Bearer <token>");
await socket.ConnectAsync(new Uri("wss://example.com/chat"), CancellationToken.None);
Console.WriteLine($"State: {socket.State}"); // Open
```

Use `wss://` (TLS) in production; `ws://` sends everything in plain text.

## Sending a Message

A message is sent as one or more fragments. Set `endOfMessage: true` on the
final fragment — for small messages a single fragment is enough:

```csharp
byte[] payload = Encoding.UTF8.GetBytes("hello server");
await socket.SendAsync(
    new ArraySegment<byte>(payload),
    WebSocketMessageType.Text,
    endOfMessage: true,
    CancellationToken.None);
```

## Receiving Messages

Receiving is the part people get wrong: one `ReceiveAsync` call returns one
fragment, not necessarily a whole message. Loop until `EndOfMessage` is true,
and handle the `Close` message type:

```csharp
var buffer = new byte[4096];
using var message = new MemoryStream();

while (socket.State == WebSocketState.Open)
{
    WebSocketReceiveResult result = await socket.ReceiveAsync(
        new ArraySegment<byte>(buffer), CancellationToken.None);

    if (result.MessageType == WebSocketMessageType.Close)
    {
        await socket.CloseAsync(
            WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None);
        break;
    }

    message.Write(buffer, 0, result.Count);

    if (result.EndOfMessage)
    {
        string text = Encoding.UTF8.GetString(message.ToArray());
        Console.WriteLine($"Received: {text}");
        message.SetLength(0);
    }
}
```

## Closing Gracefully

`CloseAsync` performs the closing handshake: it sends a close frame and waits
for the peer's close frame. `CloseOutputAsync` only sends our close frame and
returns immediately, which is useful when the receive loop will finish the
handshake. Calling `Abort()` tears the connection down without a handshake —
reserve it for error paths.

```csharp
await socket.CloseAsync(
    WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
```

## Pitfalls

- `ClientWebSocket` does not support concurrent sends or concurrent
  receives. One send loop and one receive loop is the safe pattern; guard
  sends with a `SemaphoreSlim` if several tasks need to write.
- There is no built-in reconnection. Production clients need a retry loop
  with backoff, plus re-authentication after reconnecting.
- Idle connections get dropped by proxies and load balancers. Send periodic
  keep-alive pings (`socket.Options.KeepAliveInterval`) for long-lived links.
- Always pass a `CancellationToken` with a timeout to `ConnectAsync`;
  otherwise a dead endpoint can hang the call for a long time.
- Binary and text frames are distinct. Sending UTF-8 bytes as
  `WebSocketMessageType.Binary` will confuse peers expecting text.

## Key Takeaways

- `ClientWebSocket` is built into .NET; connect with `wss://` and headers
  via `socket.Options`.
- Receiving requires looping over fragments until `EndOfMessage`.
- Only one concurrent send and one concurrent receive are allowed.
- Reconnection, keep-alive, and timeouts are your responsibility.
