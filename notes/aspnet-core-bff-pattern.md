# The Backend for Frontend (BFF) Pattern

A Backend for Frontend is a small server-side layer built for one specific
client, such as a web app, a mobile app, or a desktop app. Instead of every
client calling many microservices directly and stitching results together, the
client calls its BFF, which aggregates, trims, and reshapes data for exactly
what that client's screens need.

## Why One API per Client

A generic public API must serve everyone, so it tends to return either too much
data (every field any client might need) or too little (forcing many round
trips). A phone on a slow network wants one compact response per screen; a web
dashboard wants richer data. Separate BFFs let each client evolve its contract
independently, owned ideally by the same team that builds the client.

```text
Web app    -> Web BFF    -> Orders service, Catalog service, Identity
Mobile app -> Mobile BFF -> Orders service, Catalog service, Identity
```

## Aggregation in ASP.NET Core

A BFF endpoint fans out to downstream services, ideally in parallel, and returns
one tailored DTO. The client makes one request instead of three, and payload
shaping happens on fast server-to-server links rather than the client's network.

```csharp
app.MapGet("/api/home", async (OrdersClient orders, CatalogClient catalog) =>
{
    var ordersTask = orders.GetRecentAsync();
    var dealsTask = catalog.GetDealsAsync();
    await Task.WhenAll(ordersTask, dealsTask);
    return Results.Ok(new HomeDto(
        RecentOrders: ordersTask.Result.Select(o => new OrderSummary(o.Id, o.Total)),
        Deals: dealsTask.Result.Select(d => new DealSummary(d.Title, d.Price))));
});
```

Partial failure needs a decision per endpoint: if deals fail but orders succeed,
returning the page without deals is usually better than failing everything, so
wrap optional calls and degrade gracefully.

## Authentication: Cookie Versus Token

For browser clients, the BFF pattern pairs naturally with cookie authentication:
the BFF holds the OAuth tokens server-side and gives the browser only an
HttpOnly, Secure, SameSite session cookie. Tokens never reach JavaScript, which
removes a whole class of token-theft via XSS. The trade-off is CSRF exposure,
handled with SameSite cookies and antiforgery tokens on state-changing requests.

```csharp
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });
```

Mobile apps cannot rely on browser cookies the same way, so a mobile BFF usually
accepts a bearer access token from the app and forwards or exchanges it when
calling downstream services. Either way, the BFF is the trust boundary: it
validates the caller once, then calls internal services with its own credentials
or a propagated user token, and downstream services never face the internet
directly.

## Worked Example: Request Count

A mobile home screen needs the user profile, recent orders, and deals. Calling
services directly costs 3 client requests and 3 TLS-protected round trips over
a mobile network. With a BFF it is 1 client request; the BFF makes the same 3
calls in parallel inside the datacenter, where latency is tiny. If each mobile
round trip costs 200 ms, the direct approach spends up to 600 ms in network time
alone when sequential, while the BFF approach spends about 200 ms plus the
slowest internal call.

## Common Pitfalls

- Building one BFF per screen or per feature; the unit is the client type, not
  the page, or you recreate a tangle of tiny services.
- Putting business rules in the BFF that belong in domain services, which then
  get duplicated across web and mobile BFFs and drift apart.
- Making the BFF a dumb pass-through proxy with no shaping or aggregation; then
  it adds a hop without earning it.
- Forgetting timeouts and cancellation on downstream calls, so one slow service
  stalls every screen; set per-call timeouts and propagate cancellation tokens.

## Key Takeaways

- A BFF is a per-client server layer that aggregates and reshapes service data.
- Clients make one tailored request instead of many generic ones.
- Browser BFFs keep tokens server-side behind HttpOnly cookies; mobile BFFs use bearer tokens.
- Keep business logic in domain services; the BFF owns presentation-shaped contracts.
- Design for partial failure, timeouts, and graceful degradation per endpoint.
