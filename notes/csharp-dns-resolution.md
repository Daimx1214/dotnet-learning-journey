# DNS Resolution in C#

Before your code can open a TCP connection to `example.com`, the hostname
must be translated to an IP address. That translation is DNS resolution, and
in .NET it lives in `System.Net.Dns`.

## Resolving a Hostname

`Dns.GetHostAddressesAsync` returns every address (IPv4 and IPv6) the name
resolves to:

```csharp
using System.Net;

IPAddress[] addresses = await Dns.GetHostAddressesAsync("example.com");
foreach (IPAddress address in addresses)
{
    Console.WriteLine($"{address} ({address.AddressFamily})");
}
```

`Dns.GetHostEntryAsync` additionally returns the canonical host name and any
aliases:

```csharp
IPHostEntry entry = await Dns.GetHostEntryAsync("example.com");
Console.WriteLine($"Canonical name: {entry.HostName}");
Console.WriteLine($"Aliases: {string.Join(", ", entry.Aliases)}");
```

## Reverse Lookup

Given an IP address, you can ask for the name registered for it (a PTR
record). Many addresses have no PTR record, so expect failures:

```csharp
try
{
    IPHostEntry reverse = await Dns.GetHostEntryAsync("8.8.8.8");
    Console.WriteLine(reverse.HostName); // dns.google
}
catch (System.Net.Sockets.SocketException ex)
{
    Console.WriteLine($"No PTR record: {ex.SocketErrorCode}");
}
```

## Getting the Local Machine's Addresses

```csharp
string hostName = Dns.GetHostName();
IPHostEntry local = await Dns.GetHostEntryAsync(hostName);
foreach (IPAddress address in local.AddressList)
{
    Console.WriteLine(address);
}
```

Note that this often returns several addresses (loopback, LAN, VPN,
virtual adapters). Picking "the" local IP reliably means choosing the
address whose network matches the destination, not just taking the first.

## Checking Address Kinds

`IPAddress` has helpers that avoid manual byte inspection:

```csharp
IPAddress ip = IPAddress.Parse("127.0.0.1");
Console.WriteLine(IPAddress.IsLoopback(ip)); // True

IPAddress v6 = IPAddress.Parse("::1");
Console.WriteLine(v6.AddressFamily); // InterNetworkV6
```

## Pitfalls

- Resolution failures throw `SocketException` (for example
  `HostNotFound` or `TryAgain`). There is no "returns empty" path to check.
- DNS answers are cached by the OS resolver and by `HttpClient`'s connection
  pool. A long-running process may keep using an old address after a DNS
  change; `SocketsHttpHandler.PooledConnectionLifetime` bounds that.
- A hostname can resolve to multiple addresses for load balancing and
  failover. Connecting to only `addresses[0]` throws away that resilience —
  `TcpClient.ConnectAsync(host, port)` already tries them in order.
- Prefer the async APIs. The synchronous `Dns.GetHostAddresses` blocks a
  thread for the whole lookup, which can take seconds on a slow resolver.
- User-supplied hostnames are an SSRF risk: resolving and then connecting
  can reach internal addresses. Validate resolved IPs before connecting.

## Key Takeaways

- `Dns.GetHostAddressesAsync` / `GetHostEntryAsync` do forward lookups;
  passing an IP does a reverse (PTR) lookup.
- Failures surface as `SocketException`, not empty results.
- Multiple addresses per name are normal — use them for failover.
- Caching means DNS changes are not seen instantly by long-lived processes.
