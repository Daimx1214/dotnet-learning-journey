# IHttpContextAccessor in ASP.NET Core

`IHttpContextAccessor` gives services access to the current
`HttpContext` without passing it through every method call. It is
convenient, but the official guidance is to prefer injecting what you
need directly and use the accessor only when that is not practical.

## Registration and Use

Register it explicitly; it is not added by default in minimal hosting
scenarios unless another feature adds it.

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUserService>();
```

```csharp
public class CurrentUserService(IHttpContextAccessor accessor)
{
    public string? UserName =>
        accessor.HttpContext?.User.Identity?.Name;
}
```

## How It Works

The default implementation, `HttpContextAccessor`, stores the context
in a static `AsyncLocal<HttpContext>` holder. `AsyncLocal` flows
with the logical async execution context, so the value follows
`await` continuations within one request while staying isolated
between concurrent requests, even when they share thread-pool
threads.

## Pitfalls and When to Use

- Never store the `HttpContext` itself in a field or singleton: it is
  pooled and reused after the request ends, so a stored reference can
  point at a different user's request. Read values from it at the
  moment you need them.
- It is null outside a request, for example in background services,
  timers, and startup code. Always null-check.
- Capturing it into `Task.Run` or fire-and-forget work is unsafe: the
  request may finish and the context be recycled while the background
  work still reads it. Copy the needed values (user id, headers) into
  plain data first.
- It hides dependencies, which makes unit testing harder; a service
  that takes `ClaimsPrincipal` or a small abstraction is easier to
  test than one reaching into ambient state.
- Good uses: cross-cutting helpers deep in a call stack, such as
  audit logging that needs the current user and trace identifier.

## Key Takeaways

- `IHttpContextAccessor` exposes the current `HttpContext` via DI.
- It is backed by `AsyncLocal`, so it flows across `await` safely.
- Never store the context; read values when needed and null-check.
- It is unavailable in background work outside a request.
- Prefer explicit parameters; use the accessor sparingly.
