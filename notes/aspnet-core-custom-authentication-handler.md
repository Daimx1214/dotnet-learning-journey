# Custom Authentication Handler in ASP.NET Core

ASP.NET Core ships handlers for JWT bearer tokens, cookies and
OpenID Connect, but sometimes the credential is something else — an
API key in a header, a signed query string, a legacy token format.
For that, write a custom **authentication handler**: a class that
derives from `AuthenticationHandler<TOptions>` and turns a request
into a `ClaimsPrincipal` (or a failure).

## The Moving Parts

- **Options class** — derives from `AuthenticationSchemeOptions`,
  holds whatever the handler needs (header name, expected key,
  clock skew).
- **Handler class** — derives from `AuthenticationHandler<TOptions>`
  and overrides `HandleAuthenticateAsync()`. It reads the request,
  validates the credential, and returns `AuthenticateResult.Success`
  with a ticket, `NoResult()` when the credential is absent, or
  `Fail()` when it is present but wrong.
- **Registration** — `AddScheme<TOptions, THandler>(name, configure)`
  on `AuthenticationBuilder`, then `AddAuthentication` /
  `UseAuthentication` as usual.

```csharp
// 1. Options: what the scheme needs to know.
public sealed class ApiKeyOptions : AuthenticationSchemeOptions
{
    public string HeaderName { get; set; } = "X-Api-Key";
    public string ExpectedKey { get; set; } = string.Empty;
}

// 2. Handler: validate the header, build the principal.
public sealed class ApiKeyHandler : AuthenticationHandler<ApiKeyOptions>
{
    public ApiKeyHandler(
        IOptionsMonitor<ApiKeyOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // No credential at all: let another scheme try.
        if (!Request.Headers.TryGetValue(Options.HeaderName, out var supplied))
            return Task.FromResult(AuthenticateResult.NoResult());

        // Wrong credential: fail this scheme explicitly.
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(supplied.ToString()),
                Encoding.UTF8.GetBytes(Options.ExpectedKey)))
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "api-client"),
            new Claim("scope", "partner"),
        };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

// 3. Registration.
builder.Services
    .AddAuthentication("ApiKey")
    .AddScheme<ApiKeyOptions, ApiKeyHandler>("ApiKey", options =>
    {
        options.ExpectedKey = builder.Configuration["ApiKey"]!;
    });

app.UseAuthentication();
app.UseAuthorization();
```

## Using the Scheme

```csharp
// Only this scheme may authenticate the endpoint.
app.MapGet("/partner/orders", () => Results.Ok(orders))
   .RequireAuthorization(new AuthorizeAttribute
   {
       AuthenticationSchemes = "ApiKey"
   });

// Or combine schemes: try JWT first, fall back to the API key.
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "ApiKey";
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
});
```

## NoResult vs Fail — the Difference Matters

- `NoResult()` means "this request has nothing for me" — the
  pipeline keeps trying other schemes. Use it when the credential
  header is simply absent.
- `Fail()` means "the credential was there and it is wrong" — the
  pipeline stops and the request is unauthorized. Use it for a bad
  key, an expired token, or a bad signature.
- Returning `Fail()` when the header is missing would break
  multi-scheme setups: an endpoint that accepts either JWT or an API
  key would reject every JWT request that carries no API key header.

## Challenges and Forbids

Override `HandleChallengeAsync` to control the 401 response — for an
API key scheme, usually a `WWW-Authenticate` header and a JSON
problem body instead of a redirect to a login page:

```csharp
protected override Task HandleChallengeAsync(AuthenticationProperties properties)
{
    Response.StatusCode = StatusCodes.Status401Unauthorized;
    Response.Headers.Append("WWW-Authenticate", "ApiKey realm=\"partner\"");
    return Response.WriteAsJsonAsync(new { error = "API key required." });
}
```

## Security Notes

- Compare secrets with `CryptographicOperations.FixedTimeEquals`,
  not `==` — a plain string comparison leaks the key through timing.
- Never log the supplied key, and never put the expected key in
  source code — read it from configuration or a secret store.
- An API key is a bearer credential: anyone who has it can use it.
  Rotate keys, scope them per client, and require HTTPS so the key
  is never sent in the clear.
- A custom handler authenticates; it does not authorize. Pair it
  with policies or resource-based authorization for per-resource
  decisions.

## Key Takeaways

- Derive from `AuthenticationHandler<TOptions>`, validate the
  credential in `HandleAuthenticateAsync`, and return a ticket on
  success.
- `NoResult()` means the credential is absent (other schemes may
  try); `Fail()` means it was present and wrong.
- Compare secrets with `CryptographicOperations.FixedTimeEquals`,
  never with `==`.
- Override `HandleChallengeAsync` to control the 401 response —
  usually a `WWW-Authenticate` header and JSON, not a login redirect.
- A handler authenticates; pair it with policies or resource-based
  authorization for per-resource decisions.
