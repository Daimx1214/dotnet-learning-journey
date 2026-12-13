# LinkGenerator in ASP.NET Core

Hard-coding URLs like `$"/users/{id}"` breaks silently when routes change. `LinkGenerator` (in `Microsoft.AspNetCore.Routing`) builds URLs from your actual route table, so links stay correct when patterns move. It is the service behind `Url.Action` and `Results.CreatedAtRoute`, usable anywhere via dependency injection.

## Named Routes with Minimal APIs

Give an endpoint a name with `WithName`, then generate paths by that name:

```csharp
app.MapGet("/users/{id:int}", (int id) => Results.Ok())
   .WithName("GetUser");

app.MapPost("/users", (LinkGenerator links, CreateUser request) =>
{
    var user = Create(request);
    string? path = links.GetPathByName("GetUser", new { id = user.Id });
    return Results.Created(path, user); // Location: /users/42
});
```

`GetPathByName` returns a path only (`/users/42`). Route values that do not match a route parameter become query-string values.

## Absolute URLs

For emails, webhooks, and redirects to other systems you need scheme and host. `GetUriByName` builds the full URI, taking scheme/host from the current request when you pass the `HttpContext`:

```csharp
string? url = links.GetUriByName(
    httpContext,
    "GetUser",
    new { id = 42 });
// https://example.com/users/42
```

Outside a request — a background job sending a password-reset email — there is no `HttpContext`, so supply scheme and host explicitly:

```csharp
string? url = links.GetUriByName(
    "ResetPassword",
    new { token },
    scheme: "https",
    host: new HostString("example.com"));
```

Read the public host from configuration rather than hard-coding it, and be careful behind proxies: without forwarded-headers middleware, generated hosts can be the internal proxy address.

## Controller Actions

For MVC, `GetPathByAction` and `GetUriByAction` resolve by controller and action name instead of route name:

```csharp
string? path = links.GetPathByAction(
    httpContext,
    action: "Details",
    controller: "Users",
    values: new { id = 42 });
```

There are also `GetPathByAddress`/`GetUriByAddress` overloads taking an `EndpointAddress` for advanced scenarios.

## Why Bother

- Route changes update every generated link automatically; a renamed route fails loudly (null return) instead of producing dead links.
- Constraints and parameter transformers are honoured.
- `Results.CreatedAtRoute("GetUser", new { id })` uses the same mechanism for the `Location` header, keeping REST responses consistent.

## Pitfalls

- Generation returns `null` when no endpoint matches the name/values — for example a missing required route value. Check for null instead of assuming a string; a null `Location` header is a confusing bug.
- Route names must be unique across the app; duplicates throw at startup when endpoints are built.
- Extra values silently become query string parameters, which can leak values you meant to keep in the path or body.
- Values are URL-encoded for you, but a value containing `/` in a non-catch-all parameter still will not match the route shape on the way back in.
- `GetPathByName` without an `HttpContext` cannot apply `PathBase`; in apps hosted under a sub-path, pass the context so links include the base.

## Key Takeaways

- `LinkGenerator` builds URLs from the route table instead of string templates.
- `GetPathByName` for paths, `GetUriByName` for absolute URLs.
- Outside a request, pass scheme and host explicitly from configuration.
- `GetPathByAction` covers controller/action addressing.
- Always handle the null return when generation cannot match a route.
