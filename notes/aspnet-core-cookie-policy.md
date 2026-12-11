# Cookie Policy Middleware in ASP.NET Core

The Cookie Policy Middleware applies global rules to every cookie an
ASP.NET Core app sets: minimum SameSite mode, secure-only transport,
and consent requirements for non-essential cookies. It exists so
individual features cannot accidentally set weak cookies.

## Configuring the Policy

Add the middleware with `UseCookiePolicy` and set the options that
match your site's needs.

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();

var app = builder.Build();

app.UseCookiePolicy(new CookiePolicyOptions
{
    MinimumSameSitePolicy = SameSiteMode.Lax,
    Secure = CookieSecurePolicy.Always,
    HttpOnly = HttpOnlyPolicy.Always,
});

app.MapRazorPages();
app.Run();
```

- `MinimumSameSitePolicy` raises any cookie below that SameSite level.
- `Secure` forces the `Secure` flag so cookies travel only over HTTPS.
- `HttpOnly` forces `HttpOnly`, hiding cookies from JavaScript.

## Consent for Non-Essential Cookies

With `CheckConsentNeeded` returning true, the middleware suppresses
cookies that are not marked essential until the user consents. The
consent state itself is stored in a cookie managed through
`ITrackingConsentFeature`.

```csharp
app.UseCookiePolicy(new CookiePolicyOptions
{
    CheckConsentNeeded = context => true,
    MinimumSameSitePolicy = SameSiteMode.None,
});
```

```csharp
app.MapGet("/consent", (HttpContext ctx) =>
{
    var consent = ctx.Features.Get<ITrackingConsentFeature>();
    consent?.GrantConsent();
    return Results.Ok("Consent recorded");
});
```

Authentication cookies are marked essential by the auth handlers, so
sign-in keeps working before consent, while analytics cookies wait.

## SameSite and Cross-Site Flows

`SameSiteMode.Lax` suits most sites. `Strict` can break flows that
arrive from another site, such as following a link while signed in.
`None` allows cross-site sending but browsers then require the
`Secure` flag, and the middleware only applies `None` when the
request is HTTPS or the policy says otherwise.

## Pitfalls and When to Use

- Place `UseCookiePolicy` before authentication and any middleware
  that sets cookies, or those cookies escape the policy.
- `CookieSecurePolicy.Always` on a plain-HTTP development site makes
  cookies silently disappear; use `SameAsRequest` locally if needed.
- A minimum SameSite of `Strict` will break external identity
  provider callbacks that POST back cross-site; test sign-in flows.
- The middleware rewrites cookies at response time; it does not
  delete cookies already stored in the browser.
- Consent suppression can confuse debugging when a cookie "never
  sets"; check `ITrackingConsentFeature` state first.

## Key Takeaways

- Cookie Policy Middleware enforces rules on all cookies centrally.
- It can force SameSite minimums, `Secure`, and `HttpOnly`.
- `CheckConsentNeeded` holds back non-essential cookies pre-consent.
- Essential cookies, such as auth cookies, bypass consent checks.
- Register it early, before anything that sets cookies.
