# ASP.NET Core Policy-Based Authorization

Role checks (`[Authorize(Roles = "Admin")]`) answer "who are you?" but not "are you allowed to do this, to this thing, right now?" Policy-based authorization answers the second question. A policy is a named bundle of requirements evaluated by handlers, and it keeps authorization logic out of controllers and in one testable place.

## Defining Policies

Register policies in `Program.cs` with `AddAuthorizationBuilder` (the modern API; `AddAuthorization` still works):

```csharp
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("CanEditDocument", policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Editor")
        .RequireClaim("department", "legal"))
    .AddPolicy("SeniorOnly", policy => policy
        .RequireAssertion(ctx =>
            ctx.User.HasClaim(c => c.Type == "years-of-service"
                && int.Parse(c.Value) >= 5)));
```

Apply a policy with the attribute, on a controller or an action:

```csharp
[Authorize(Policy = "CanEditDocument")]
[HttpPut("{id}")]
public IActionResult Update(int id, DocumentDto dto) { ... }
```

Requirements compose with AND semantics: every requirement in the policy must succeed. `RequireRole` and `RequireClaim` are built-in requirements; `RequireAssertion` takes an inline predicate for one-off rules.

## Custom Requirements and Handlers

For rules that need services (a database lookup, a time window), define a requirement and a handler:

```csharp
public sealed record MinimumAgeRequirement(int Age) : IAuthorizationRequirement;

public sealed class MinimumAgeHandler : AuthorizationHandler<MinimumAgeRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        MinimumAgeRequirement requirement)
    {
        var birthDate = context.User.FindFirst("birthdate")?.Value;
        if (birthDate is not null
            && DateOnly.Parse(birthDate).AddYears(requirement.Age) <= DateOnly.FromDateTime(DateTime.Today))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
```

Register the handler as a service — handlers are resolved from DI, so they can take a `DbContext` or any other dependency:

```csharp
builder.Services.AddSingleton<IAuthorizationHandler, MinimumAgeHandler>();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Over21", p => p.AddRequirements(new MinimumAgeRequirement(21)));
```

One handler class can handle several requirement types by implementing `AuthorizationHandler<T1, T2>` or by inheriting the non-generic `AuthorizationHandler` and checking `context.Requirements` manually.

## Resource-Based Authorization

Some decisions depend on the resource itself — "can this user edit *this* document?" Attribute policies cannot see the document, so inject `IAuthorizationService` and evaluate imperatively:

```csharp
public sealed record DocumentOwnerRequirement : IAuthorizationRequirement;

public sealed class DocumentOwnerHandler
    : AuthorizationHandler<DocumentOwnerRequirement, Document>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DocumentOwnerRequirement requirement,
        Document resource)
    {
        if (context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value == resource.OwnerId)
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}

// In the controller:
var result = await _authorizationService.AuthorizeAsync(
    User, document, "DocumentOwner");
if (!result.Succeeded) return Forbid();
```

The typed handler `AuthorizationHandler<TRequirement, TResource>` only runs when the resource type matches, which keeps handlers small and specific.

## Evaluation Order and Combining Policies

- Requirements within one policy are ANDed; a policy succeeds only when every requirement succeeds (or is not evaluated because an earlier handler already failed it — handlers run until the outcome is decided).
- Multiple `[Authorize]` attributes on the same action are ANDed as well: the action requires all of them.
- A handler may call `context.Succeed(requirement)` for a requirement it owns; it must never succeed a requirement it does not understand.
- The default policy (`[Authorize]` with no policy name) requires an authenticated user. A **fallback policy** applies to every endpoint that has no `[Authorize]` or `[AllowAnonymous]`:

```csharp
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());
```

A fallback policy turns the default from "open unless protected" into "protected unless explicitly opened" — the safer posture for an API. Use `[AllowAnonymous]` deliberately on the few endpoints that must stay public (login, health checks).

## Key Takeaways

- Policies bundle requirements under a name; `[Authorize(Policy = "...")]` keeps the rule in one place instead of scattering role strings through controllers.
- Custom requirements pair with `AuthorizationHandler<T>` classes resolved from DI, so authorization logic can use databases and other services.
- Resource-based authorization needs `IAuthorizationService.AuthorizeAsync(user, resource, policy)` because attributes cannot see the resource being acted on.
- Requirements inside a policy are ANDed, and multiple `[Authorize]` attributes are ANDed too — there is no OR at the attribute level; express OR inside a single requirement or handler.
- A fallback policy flips the default to deny-by-default, which is the right starting point for most APIs.
