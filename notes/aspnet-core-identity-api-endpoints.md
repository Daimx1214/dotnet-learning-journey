# ASP.NET Core Identity API Endpoints

ASP.NET Core 8 introduced built-in Identity API endpoints: a set of minimal-API routes for registration, login, token refresh, email confirmation, and password reset, designed for single-page applications and mobile clients that authenticate with bearer tokens instead of cookies.

## The One-Line Setup

`MapIdentityApi<TUser>()` maps the whole set of endpoints at once. The code below is a complete, working starting point:

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAuthorization();

// Bearer-token authentication for the Identity endpoints.
builder.Services.AddIdentityApiEndpoints<AppUser>()
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Maps /register, /login, /refresh, /confirmEmail, and the rest under /identity.
app.MapIdentityApi<AppUser>();

app.Run();

public class AppUser : IdentityUser { }

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
}
```

`AddIdentityApiEndpoints<TUser>()` registers the Identity services with API-friendly defaults (no cookie sign-in redirects, no UI pages), and `AddBearerToken` registers the bearer-token handler that validates the tokens these endpoints issue.

## The Built-In Routes

All routes are under the prefix passed to `MapIdentityApi`, for example `/identity`:

| Route | Method | Purpose |
| --- | --- | --- |
| `/register` | POST | Creates a user from an email and password |
| `/login` | POST | Returns a bearer access token (and refresh token) |
| `/refresh` | POST | Exchanges a refresh token for a new access token |
| `/confirmEmail` | GET | Confirms a user's email from the token in the link |
| `/resendConfirmationEmail` | POST | Sends a new confirmation email |
| `/forgotPassword` | POST | Sends a password-reset email |
| `/resetPassword` | POST | Resets the password using the emailed token |
| `/manage/info` | GET / POST | Reads or updates the current user's profile |
| `/manage/2fa` | POST | Enables or disables two-factor authentication |

A login request and its response look like this:

```http
POST /identity/login HTTP/1.1
Content-Type: application/json

{ "email": "daim@example.com", "password": "P@ssw0rd!" }
```

```json
{
  "tokenType": "Bearer",
  "accessToken": "CfDJ8...",
  "expiresIn": 3600,
  "refreshToken": "CfDJ8..."
}
```

The client sends the access token on later requests in the `Authorization: Bearer <token>` header.

## Cookie vs Bearer: Which to Use

- **Bearer tokens** suit SPAs and mobile apps: the client stores the token, sends it explicitly, and the API stays stateless. This is what `MapIdentityApi` is built for.
- **Cookies** suit server-rendered Blazor or Razor Pages apps: the browser manages the cookie automatically, and you get built-in CSRF protection patterns. Use `AddIdentity` with cookie authentication instead of the API endpoints in that case.

Never store a bearer token in `localStorage` for a high-value application if you can avoid it; prefer an in-memory store with a refresh-token flow, or an HttpOnly cookie handled by a backend-for-frontend, because JavaScript-accessible storage is exposed to cross-site scripting (XSS).

## Token Expiry Defaults

The access token issued by `/login` expires after **1 hour** by default, and the refresh token after **14 days**. The refresh token is what keeps a user signed in without re-entering their password: the client calls `/refresh` before the access token expires. Configure these values through `BearerTokenOptions`:

```csharp
builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
{
    options.BearerTokenExpiration = TimeSpan.FromMinutes(30);
    options.RefreshTokenExpiration = TimeSpan.FromDays(7);
});
```

Shorter access-token lifetimes limit the damage if a token leaks; the refresh token is the long-lived credential, so protect it like a password.

## Customizing the Endpoints

`AddIdentityApiEndpoints` accepts an options action for password rules, lockout, and sign-in requirements:

```csharp
builder.Services.AddIdentityApiEndpoints<AppUser>(options =>
{
    options.Password.RequiredLength = 10;
    options.Password.RequireNonAlphanumeric = true;
    options.SignIn.RequireConfirmedEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<AppDbContext>();
```

To add your own routes alongside the built-in ones, map them in the same group and protect them with the same scheme:

```csharp
var identity = app.MapGroup("/identity");
identity.MapIdentityApi<AppUser>();

identity.MapGet("/me", (ClaimsPrincipal user) =>
    Results.Ok(new { Email = user.Identity?.Name }))
    .RequireAuthorization();
```

## What the Endpoints Do Not Do

The built-in endpoints cover authentication, not your application's domain logic. They do not send the emails themselves: you must register an `IEmailSender<AppUser>` implementation (for example via SendGrid or SMTP), or `/confirmEmail`, `/forgotPassword`, and `/resendConfirmationEmail` will fail at runtime. They also do not define roles or authorization policies; add `AddRoles<IdentityRole>()` and `RequireAuthorization("PolicyName")` for that.

## Key Takeaways

- `MapIdentityApi<TUser>()` (ASP.NET Core 8+) maps register, login, refresh, email confirmation, password reset, and account-management routes in one call.
- Pair it with `AddIdentityApiEndpoints<TUser>()` and `AddBearerToken(IdentityConstants.BearerScheme)` for stateless bearer-token auth.
- Access tokens expire after 1 hour and refresh tokens after 14 days by default; tune both through `BearerTokenOptions`.
- Bearer tokens suit SPAs and mobile clients; cookies suit server-rendered Blazor and Razor Pages apps.
- Set password, lockout, and email-confirmation rules in the `AddIdentityApiEndpoints` options action.
- You must register an `IEmailSender<AppUser>` yourself; the confirmation and reset endpoints cannot send mail without one.
