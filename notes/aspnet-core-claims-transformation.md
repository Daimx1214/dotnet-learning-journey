# Claims Transformation in ASP.NET Core

Authentication tells you *who* the user is; authorization decides what
they may do. `IClaimsTransformation` sits between the two: it takes the
`ClaimsPrincipal` the authentication handler built and returns an enriched
one — extra claims added, stale ones removed — before authorization runs.
It is the right place for "every request needs a `department` claim that
the identity provider never sends".

## How It Works

Register a class implementing `IClaimsTransformation` and the framework
calls `TransformAsync` once per authentication — typically once per
request for cookie auth (after the cookie is validated) and once per
token validation for JWT bearer auth.

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

public sealed class DepartmentClaimsTransformation : IClaimsTransformation
{
    private readonly IUserDirectory _directory;

    public DepartmentClaimsTransformation(IUserDirectory directory)
        => _directory = directory;

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity
            || !identity.IsAuthenticated)
            return principal;

        // Never mutate the incoming principal — clone it first
        var clone = principal.Clone();
        var cloneIdentity = (ClaimsIdentity)clone.Identity!;

        var userId = clone.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId is null) return principal;

        var department = await _directory.GetDepartmentAsync(userId);
        if (department is not null
            && clone.FindFirst("department") is null)
        {
            cloneIdentity.AddClaim(new Claim("department", department));
        }

        return clone;
    }
}

// Registration:
builder.Services.AddScoped<IClaimsTransformation, DepartmentClaimsTransformation>();
```

Key detail: **clone before mutating**. The incoming principal may be
shared or cached by the authentication handler; mutating it in place can
leak claims into other requests or corrupt the handler's own state.

## Enriching the Principal: What Belongs Here

Good candidates for transformation:

- **Lookup claims** — department, cost centre, subscription tier, tenant
  id — fetched from your own database by user id.
- **Derived claims** — `is-manager` computed from a role list, a
  `clearance-level` computed from several attributes.
- **Normalized claims** — the IdP sends `groups`, your policies expect
  `roles`; map one to the other here, once, instead of in every policy.

Bad candidates:

- **Anything expensive and uncached** — transformation runs on every
  request, so a database round-trip per request is a tax on every call.
- **Permissions that change mid-session** — claims are a snapshot; if a
  permission can be revoked while the user is logged in, check it live
  in the handler or policy, not in a claim.
- **Secrets** — claims travel in cookies/tokens and show up in logs; never
  put passwords, API keys, or tokens in them.

## Caching: The Performance Rule

`TransformAsync` runs per request, so cache the lookup. The natural cache
key is the user id plus whatever determines the claims (a version stamp
or a timestamp). `IMemoryCache` is enough for a single server; use
`IDistributedCache` if the app runs on multiple nodes.

```csharp
public sealed class CachedDepartmentClaimsTransformation : IClaimsTransformation
{
    private readonly IMemoryCache _cache;
    private readonly IUserDirectory _directory;

    public CachedDepartmentClaimsTransformation(
        IMemoryCache cache, IUserDirectory directory)
    {
        _cache = cache;
        _directory = directory;
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        // ... clone + userId as before ...

        var department = await _cache.GetOrCreateAsync(
            $"dept:{userId}",
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
                return await _directory.GetDepartmentAsync(userId);
            });

        // ... add the claim to the clone ...
        return clone;
    }
}
```

A 10-minute cache means a department change takes at most 10 minutes to
reach the user. If that delay is unacceptable, shorten the TTL or evict
the key when the department changes — the same invalidation problem as
any other cache.

## Common Pitfalls

**Running for anonymous users.** `TransformAsync` is invoked even when
there is no authenticated identity (e.g. for the anonymous principal on
public endpoints). Always check `IsAuthenticated` first and return the
principal untouched — otherwise you do a wasted lookup (or a crash on a
missing `NameIdentifier`) on every public request.

**Registering as Singleton with scoped dependencies.** The transformation
runs inside the request scope. Register it as `Scoped` (or `Transient`)
if it depends on a `DbContext` or any other scoped service; a Singleton
holding a scoped service will throw (or worse, share one `DbContext`
across requests).

**Adding the same claim twice.** Without the `FindFirst("department")
is null` guard, a second transformation pass — or a re-authentication in
the same request — duplicates the claim. Duplicate claims break
`FindFirst` (it returns the first) and confuse policies that count
claims. Always check before adding, or use a claim type you control and
remove-then-add.

**Assuming it runs once per login.** With cookie authentication it runs
on every request (the cookie is re-validated each time). With JWT bearer
it runs once per token validation — but tokens are validated per request
too, unless the handler caches the result. Design as if it runs on every
request, because it effectively does.

## Worked Example: Request Count Without Caching

An API serves 1,000 requests per minute from authenticated users, and the
transformation does one database lookup per call (average 8 ms).

- Without caching: 1,000 lookups/minute = ~16.7 per second, adding
  8 ms of latency to every request and 1,000 extra queries a minute
  against the user directory.
- With a 10-minute `IMemoryCache` entry per user and, say, 50 distinct
  active users: the first request per user per 10 minutes hits the
  database — about 50 lookups per 10 minutes, i.e. **5 per minute**
  instead of 1,000. A 200× reduction, and the added latency disappears
  for 99.5% of requests (995 of every 1,000 are cache hits).

The trade-off is the staleness window: a department change is visible
within 10 minutes at most. For most authorization data that is an easy
trade; for a permission revocation it is not — revoke live, not via a
cached claim.

## Key Takeaways

- `IClaimsTransformation` enriches the principal between authentication
  and authorization — the right place for lookup and derived claims.
- Always clone the principal before mutating it; never modify the
  instance the authentication handler gave you.
- Transformation runs on (effectively) every request, so cache the
  lookup — uncached, it taxes every call with a database round-trip.
- Check `IsAuthenticated` first; the transformation also runs for
  anonymous principals on public endpoints.
- Register as Scoped when depending on scoped services like a
  `DbContext`; a Singleton holding one will break.
- Guard against duplicate claims with a `FindFirst` check, and remember
  claims are a snapshot — revocations need a live check, not a claim.
