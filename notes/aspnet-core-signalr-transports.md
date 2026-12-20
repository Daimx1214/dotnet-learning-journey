# SignalR Transports: WebSockets, Server-Sent Events, and Long Polling

ASP.NET Core SignalR gives you real-time, server-push communication without
forcing you to pick a wire protocol up front. Under the hood it negotiates one
of three transports with the client, in a fixed order of preference, and falls
back to the next one when the preferred transport is not available. Knowing
what each transport does matters when you debug connection problems behind
proxies, load balancers, or older infrastructure.

## The Three Transports

| Transport | Direction | How it works | Typical use |
| --- | --- | --- | --- |
| WebSockets | Full duplex | A persistent TCP connection upgraded from HTTP; both sides send frames at any time | Default choice; lowest overhead and latency |
| Server-Sent Events (SSE) | Server to client only | A long-lived HTTP response streaming `text/event-stream`; client sends use separate POST requests | Fallback when WebSockets are blocked |
| Long Polling | Simulated duplex | Client repeatedly issues GET requests that the server holds open until data arrives or a timeout passes | Last-resort fallback; works almost everywhere |

WebSockets are the only truly bidirectional transport. With SSE and Long
Polling, server-to-client messages ride the long-lived response, while
client-to-server invocations are sent as separate HTTP POSTs. SignalR hides
this asymmetry behind the hub API, so your hub code looks identical either way.

## The Negotiate Handshake

Before any transport opens, the client sends a `POST` to the hub endpoint with
`/negotiate` appended, for example `/chatHub/negotiate?negotiateVersion=1`.
The server responds with a connection ID, a connection token, and the list of
transports it supports:

```json
{
  "connectionId": "abc123",
  "connectionToken": "xyz789",
  "negotiateVersion": 1,
  "availableTransports": [
    { "transport": "WebSockets", "transferFormats": ["Text", "Binary"] },
    { "transport": "ServerSentEvents", "transferFormats": ["Text"] },
    { "transport": "LongPolling", "transferFormats": ["Text", "Binary"] }
  ]
}
```

The client then tries the transports in order — WebSockets first, then SSE,
then Long Polling — using the connection token in the subsequent request.
Only after a transport connects does the SignalR protocol handshake happen,
where the client announces the protocol (`json` or `messagepack`) it wants.

You can skip negotiation for WebSockets by setting `skipNegotiation: true`
with `transport: HttpTransportType.WebSockets` on the client, but then you
lose fallback entirely and must supply any auth token via the query string.

## When Each Transport Is Chosen

- **WebSockets** are chosen when the server, any reverse proxy in between, and
  the client all support the HTTP Upgrade handshake. This is the normal path
  on modern infrastructure.
- **Server-Sent Events** are chosen when WebSockets fail but a streaming HTTP
  response survives — for example, some corporate proxies strip the Upgrade
  header but pass ordinary HTTP.
- **Long Polling** is chosen when even streaming responses are buffered or
  blocked. It has the highest overhead because every message batch costs a
  new HTTP request/response cycle, but it traverses almost any network.

You can restrict the allowed transports on both sides. On the server:

```csharp
app.MapHub<ChatHub>("/chatHub", options =>
{
    options.Transports = HttpTransportType.WebSockets |
                         HttpTransportType.LongPolling;
});
```

On the JavaScript client, pass `transport: signalR.HttpTransportType.WebSockets`
in the connection builder options to force a single transport.

## Load Balancers and Sticky Sessions

A SignalR connection lives in the memory of one server instance. If a load
balancer sends the negotiate request to server A and the WebSocket upgrade to
server B, the connection fails because B has never seen that connection ID.
Two standard fixes:

1. **Sticky sessions** (session affinity) on the load balancer, so all
   requests from one client land on the same instance for the connection's
   lifetime. This is required for SSE and Long Polling, where a single
   logical connection spans many HTTP requests.
2. **A backplane** such as Azure SignalR Service or Redis, which lets
   instances forward messages to connections hosted elsewhere. A backplane
   does not remove the stickiness requirement for SSE/Long Polling, but it
   makes broadcasting across instances work.

WebSockets-only deployments are the most forgiving: after the upgrade, all
traffic stays on one TCP connection to one instance, so only the initial
request needs to reach the right server — and with `skipNegotiation`, there
is just one request total.

## Key Takeaways

- SignalR prefers WebSockets, then Server-Sent Events, then Long Polling, and
  falls back automatically during connection setup.
- The negotiate request returns a connection token and the supported
  transports; the protocol handshake happens after a transport connects.
- SSE and Long Polling are asymmetric: server push rides a long-lived
  response, client sends are separate POSTs.
- Behind a load balancer, enable sticky sessions, and add a backplane
  (Azure SignalR or Redis) when broadcasting across instances.
