# HTTP Method Override in ASP.NET Core

HTML forms can only send GET and POST, but REST-style apps model updates as PUT/PATCH
and deletes as DELETE. The workaround is method override: send a POST with a header or
form field naming the real verb, and let middleware rewrite the method before routing.

## The convention

The de facto standard header is `X-HTTP-Method-Override`. Clients send:

```text
POST /orders/42 HTTP/1.1
X-HTTP-Method-Override: DELETE
Content-Type: application/x-www-form-urlencoded

__RequestVerificationToken=...
```

The server treats the request as `DELETE /orders/42` for routing and endpoint
selection. Rails, Laravel, and Express have the same `_method`/`method-override` idea.

## Enabling it in ASP.NET Core

ASP.NET Core ships the middleware in the framework; no package is needed:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

var app = builder.Build();

app.UseHttpMethodOverride();   // before routing
app.UseRouting();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

Ordering is the part people get wrong. `UseHttpMethodOverride` must run **before**
`UseRouting` (and therefore before endpoint execution), because routing matches on
`HttpContext.Request.Method`. If the override runs after routing, the POST route has
already been selected — or no route matched at all — and the rewritten verb has no
effect.

By default the middleware checks the `X-HTTP-Method-Override` header and, for form
posts, a form field of the same name. The field name is configurable:

```csharp
app.UseHttpMethodOverride(new HttpMethodOverrideOptions
{
    FormFieldName = "_method"
});
```

With that, a Razor form can do:

```html
<form method="post" action="/orders/42">
    <input type="hidden" name="_method" value="DELETE" />
    @Html.AntiForgeryToken()
    <button type="submit">Delete order</button>
</form>
```

## Rules and limits

- **Only POST can be overridden.** The middleware ignores the header on GET, PUT, and
  every other verb. This is deliberate: GET must stay safe and idempotent, and letting
  a GET masquerade as DELETE would let any `<img>` tag or link prefetcher trigger
  destructive actions.
- The override value replaces `Request.Method` outright; downstream middleware, logs
  that read `Request.Method`, and `[HttpDelete]`-style attributes all see the new verb.
  The original POST is not preserved anywhere unless you capture it yourself.
- It applies to form posts and header-based clients alike, so API clients stuck behind
  proxies that block PUT/DELETE can use it too.

## Security considerations

Method override changes routing, not trust. A few things to keep in mind:

- **CSRF protection is still required.** The request is still a browser form POST with
  cookies attached, so antiforgery tokens (`@Html.AntiForgeryToken()` and
  `[ValidateAntiForgeryToken]`, or the automatic validation in Razor Pages) remain
  essential. Overriding to DELETE does not make the request any less forgeable.
- **Authorisation still applies.** Because the verb is rewritten before routing, the
  DELETE endpoint's `[Authorize]` policies run as normal. That is the correct behaviour
  — but verify no endpoint assumes "only real DELETE requests reach me, so the caller
  must be a trusted API client". With override enabled, any authenticated browser form
  can reach it.
- **Validate the target verb** if your app only expects a subset. The middleware will
  happily rewrite to any string in the header; unmatched verbs simply 404 at routing,
  but an unexpected verb matching an unexpected endpoint is worth ruling out in
  sensitive apps.
- Some proxies/WAFs strip `X-HTTP-Method-Override`; if it works locally but not in
  production, check the edge layer.

## When to use it

Use it for server-rendered forms needing PUT/PATCH/DELETE semantics, or legacy clients
that cannot send those verbs. For a JSON API consumed by `fetch`, skip it — `fetch`
sends any verb directly.

## Key Takeaways

- HTML forms only send GET/POST; `X-HTTP-Method-Override` lets a POST declare its real
  verb.
- Enable with `app.UseHttpMethodOverride()` **before** `UseRouting`, or routing matches
  the wrong verb.
- Only POST requests are overridden; GET can never be turned into a destructive verb.
- Antiforgery tokens and authorisation policies are still fully required.
