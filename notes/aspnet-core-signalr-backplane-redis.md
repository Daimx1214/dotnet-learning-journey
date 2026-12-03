# SignalR Redis Backplane

## Why a Backplane Is Needed

A SignalR hub keeps its connection list in server memory. That works on one server, but with two or more servers behind a load balancer, a client connected to server A cannot receive a message sent from server B — server B simply does not know that connection exists. A **backplane** fixes this: every server publishes each message to a shared channel, and every server forwards messages from that channel to its own connected clients.

## AddStackExchangeRedis

The Redis backplane is added with `AddStackExchangeRedis` on the SignalR builder. You need the `Microsoft.AspNetCore.SignalR.StackExchangeRedis` package:

```csharp
builder.Services.AddSignalR()
    .AddStackExchangeRedis("localhost:6379", options =>
    {
        options.Configuration.ChannelPrefix = "MyApp";
    });
```

The connection string points at your Redis instance (or a comma-separated list for a cluster). `ChannelPrefix` namespaces the pub/sub channels so several applications can share one Redis server without receiving each other's messages.

## Scale-Out Across Servers

With the backplane in place, scaling out is straightforward: run the same application on N servers behind a load balancer and every server behaves as one logical hub. A call to `Clients.All.SendAsync(...)` from any server is published to Redis once, delivered to all N servers, and each server sends it to the clients connected to it. Message ordering is per-publisher rather than global, which is fine for notifications, chat, and dashboards.

```csharp
public sealed class ChatHub : Hub
{
    public async Task SendMessage(string user, string message)
    {
        // Reaches clients on every server, not just this one.
        await Clients.All.SendAsync("ReceiveMessage", user, message);
    }
}
```

## Sticky Sessions Not Needed With a Backplane

A common misconception is that SignalR always needs sticky sessions. Without a backplane, stickiness is required because a client's connection lives on exactly one server. With a backplane, it is not: a message sent from any server reaches the client through whichever server holds its connection. You can still use sticky sessions if you want (they reduce cross-server hops for server-to-client traffic), but they are no longer a correctness requirement — a client reconnecting to a different server after a failover keeps working.

## Message Fan-Out

Fan-out is the cost of the backplane: one `SendAsync` to a group of clients spread across N servers becomes N deliveries (one per server) plus the Redis publish. Group messages work the same way — group membership is tracked through the backplane, so `Clients.Group("room-1")` reaches members on all servers. Keep messages small and avoid broadcasting high-frequency updates (for example, per-frame game state) to `Clients.All`; target groups instead, and consider sending a compact payload that clients expand locally.

## When to Use Redis vs Azure SignalR Service

Use the **Redis backplane** when you already run Redis, you self-host, or you want to keep traffic inside your own network. It adds a Redis dependency you must operate (failover, persistence of nothing — pub/sub is transient, so a Redis restart drops in-flight messages) and you still scale the app servers yourself. Use **Azure SignalR Service** when you want a managed option: it removes the backplane from your servers entirely, handles scale-out, sticky routing, and presence for you, and is the better choice if your app servers are in Azure or you expect large connection counts. Both solve the same problem; the difference is who operates the message bus.

## Key Takeaways

- A backplane shares every SignalR message between servers via Redis pub/sub, so any server can reach any client.
- `AddStackExchangeRedis` wires it up; `ChannelPrefix` isolates one application's channels on shared Redis.
- With a backplane, sticky sessions are optional, not required — reconnecting to another server still works.
- Each broadcast fans out to every server, so prefer targeted group messages and small payloads.
- Choose the Redis backplane for self-hosted setups where you already run Redis; choose Azure SignalR Service for a managed, Azure-native option.
