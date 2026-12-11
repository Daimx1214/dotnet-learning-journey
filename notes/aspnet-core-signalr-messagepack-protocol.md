# SignalR MessagePack Protocol

SignalR sends hub messages using a hub protocol. JSON is the default,
but ASP.NET Core also ships a MessagePack protocol: a compact binary
format that produces smaller payloads and faster serialization than
JSON, at the cost of human readability.

## Why Switch Protocols?

JSON repeats property names in every message and encodes numbers as
text. MessagePack encodes the same data in binary, which typically
shrinks messages noticeably and reduces CPU on both ends. That
matters for high-frequency updates such as live dashboards, games,
or telemetry streams.

## Enabling MessagePack on the Server

Add the `Microsoft.AspNetCore.SignalR.Protocols.MessagePack` package,
then call `AddMessagePackProtocol` on the SignalR builder.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR()
    .AddMessagePackProtocol();

var app = builder.Build();
app.MapHub<ChatHub>("/chat");
app.Run();
```

The server negotiates the protocol during the handshake, so JSON
clients and MessagePack clients can connect to the same hub.

## Enabling It on a .NET Client

The client needs the matching package,
`Microsoft.AspNetCore.SignalR.Client` plus the MessagePack protocol
package, and one builder call.

```csharp
var connection = new HubConnectionBuilder()
    .WithUrl("https://localhost:5001/chat")
    .AddMessagePackProtocol()
    .Build();

await connection.StartAsync();
await connection.InvokeAsync("SendMessage", "Ali", "Hello");
```

JavaScript clients use the `@microsoft/signalr-protocol-msgpack`
package and pass its protocol instance to `withHubProtocol`.

## How Data Is Serialized

MessagePack serializes objects by position when using the default
options in SignalR, so property order matters for compatibility.
Renaming a property is safe, but reordering or inserting properties
in the middle breaks older clients. Appending new properties at the
end is the safe way to evolve a message type.

```csharp
public class ChatMessage
{
    public string User { get; set; } = "";
    public string Text { get; set; } = "";
    // Add new properties here, at the end, never in the middle.
    public DateTimeOffset SentAt { get; set; }
}
```

Custom formatters and options can be supplied through
`AddMessagePackProtocol(options => ...)` when a type needs special
handling, for example for `DateTime` or polymorphic payloads.

## Pitfalls and When to Use

- Binary payloads are hard to inspect in browser dev tools; keep JSON
  during early development and switch when size or speed matters.
- Property order is part of the wire contract with default options;
  treat reordering as a breaking change.
- Every client must opt in explicitly; a client without the protocol
  simply falls back to JSON negotiation.
- MessagePack does not compress; for large text payloads, transport
  compression may help more than the protocol change.
- Test with the real client mix, because a misconfigured client can
  fail the handshake instead of degrading gracefully.

## Key Takeaways

- MessagePack is SignalR's built-in binary hub protocol.
- It shrinks payloads and speeds serialization versus JSON.
- Enable it with `AddMessagePackProtocol` on server and client.
- Protocol negotiation lets JSON and MessagePack clients coexist.
- With default options, property order is a compatibility contract.
