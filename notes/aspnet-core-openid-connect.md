# OpenID Connect and OAuth 2.0 in ASP.NET Core

OpenID Connect (OIDC) is an identity layer on top of OAuth 2.0. OAuth 2.0
answers "can this app act on the user's behalf?" (authorization); OIDC
adds "who is this user?" (authentication) by returning an ID token — a
signed JWT with claims about the user — alongside the access token.

## The authorization code flow with PKCE

For a web app the standard flow is authorization code + PKCE (Proof Key
for Code Exchange). PKCE replaces the client secret for public clients
and is recommended even for confidential clients:

1. The app generates a random `code_verifier` and sends its SHA-256 hash
   (`code_challenge`) to the identity provider.
2. The user signs in at the provider, which redirects back with a one-time
   `code`.
3. The app exchanges the code for tokens, proving it created the challenge
   by sending the original `code_verifier`. An intercepted code is useless
   without the verifier.

The older implicit flow (tokens returned directly in the URL fragment)
is deprecated and should not be used.

## Wiring it up with AddOpenIdConnect

```csharp
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
})
.AddCookie()
.AddOpenIdConnect(options =>
{
    options.Authority = "https://login.microsoftonline.com/<tenant-id>/v2.0";
    options.ClientId = "<client-id>";
    options.ClientSecret = "<client-secret>";
    options.ResponseType = OpenIdConnectResponseType.Code;
    options.UsePkce = true; // on by default in .NET 6+
    options.SaveTokens = true;
    options.Scope.Add("openid");
    options.Scope.Add("profile");
    options.Scope.Add("email");
    options.Scope.Add("api.read");
});
```

`UsePkce = true` makes the handler generate the verifier/challenge
automatically. `SaveTokens = true` keeps the tokens in the auth cookie so
the app can read them later with `HttpContext.GetTokenAsync("access_token")`.

## ID token vs access token

| Token | Audience | Purpose |
|---|---|---|
| ID token | Your app (the client id) | Proves who the user is; read its claims, never send it to an API |
| Access token | The API (a resource/audience) | Grants access to a protected API; opaque or JWT, never parsed for identity |
| Refresh token | The identity provider | Gets new access tokens without another login (when the provider issues one) |

A common mistake is sending the ID token to an API as if it were an
access token. APIs must validate the access token's audience and issuer;
the ID token's audience is your client, so an API should reject it.

## Scopes and claims

Scopes are the permissions the app asks for, agreed at login time.
`openid`, `profile`, and `email` are OIDC scopes that fill the ID token
with claims. Custom scopes such as `api.read` are for the access token.

Claims arrive in `HttpContext.User` as a `ClaimsPrincipal`:

```csharp
var name = User.FindFirst("name")?.Value;
var email = User.FindFirst(ClaimTypes.Email)?.Value;
var subject = User.FindFirst("sub")?.Value; // stable user id at the provider
```

Claim names vary by provider. Map them explicitly when needed with
`options.TokenValidationParameters.NameClaimType` and
`RoleClaimType`, and never trust a claim the app itself did not validate
through the provider's signed token.

## Logout

Signing out of the app is not the same as signing out of the provider.
`SignOutAsync` with both schemes ends the local cookie and redirects to
the provider's end-session endpoint:

```csharp
public async Task<IActionResult> Logout()
{
    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    await HttpContext.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme);
    return RedirectToAction("Index", "Home");
}
```

If only the cookie is cleared, the next login silently re-authenticates
because the provider session is still alive — a real issue on shared
computers.

## The BFF (Backend for Frontend) pattern

A browser SPA should not hold tokens in JavaScript storage: anything in
`localStorage` is readable by any script running on the page, including a
compromised dependency. The Backend for Frontend pattern keeps tokens
server-side instead:

- The browser talks only to the ASP.NET Core backend with a same-site,
  HTTP-only cookie.
- The backend (the BFF) holds the access/refresh tokens and attaches them
  when calling downstream APIs.
- Tokens never reach the browser, so an XSS flaw cannot steal them.

Use the BFF pattern for SPAs and Blazor WebAssembly apps that call
protected APIs; the plain cookie + OIDC setup above is already the right
shape for server-rendered apps.

## Key Takeaways

- OIDC adds identity (ID token + claims) on top of OAuth 2.0 authorization (access token).
- Always use the authorization code flow with PKCE; the implicit flow is deprecated.
- ID tokens prove who the user is to your app; access tokens grant API access — never swap them.
- Scopes decide which claims and API permissions the login grants; request only what you need.
- Logout must clear both the local cookie and the provider session, or login silently resumes.
