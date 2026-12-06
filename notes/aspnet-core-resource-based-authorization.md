# Resource-Based Authorization in ASP.NET Core

Policy-based authorization answers "does this user have the Admin
role?" Resource-based authorization answers "may *this user* edit
*this document*?" — the decision depends on the resource itself, not
just on who the user is. ASP.NET Core handles it through
`IAuthorizationService`, which takes the user, the resource, and a
requirement, and runs authorization handlers that can inspect the
resource.

## The Pieces

- A **requirement** — a marker class describing the operation, e.g.
  `SameAuthorRequirement` or an `OperationAuthorizationRequirement`
  like `Operations.Update`.
- A **handler** — derives from
  `AuthorizationHandler<TRequirement, TResource>` and sets
  `context.Succeed(requirement)` when the user may perform the
  operation on that resource.
- The **call site** — a controller or endpoint calls
  `IAuthorizationService.AuthorizeAsync(User, resource, requirement)`
  and returns `Forbid()` when it fails.

```csharp
// 1. The requirement: "the user must own this document".
public sealed class SameAuthorRequirement : IAuthorizationRequirement { }

// 2. The handler: inspects the resource, not just the user.
public sealed class SameAuthorHandler
    : AuthorizationHandler<SameAuthorRequirement, Document>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SameAuthorRequirement requirement,
        Document resource)
    {
        string? userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null && resource.AuthorId == userId)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

// 3. Registration.
builder.Services.AddSingleton<IAuthorizationHandler, SameAuthorHandler>();
```

## Using It in a Controller

```csharp
[ApiController]
[Route("documents")]
public sealed class DocumentsController : ControllerBase
{
    private readonly IAuthorizationService _authorization;
    private readonly IDocumentStore _store;

    public DocumentsController(IAuthorizationService authorization, IDocumentStore store)
    {
        _authorization = authorization;
        _store = store;
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] Document draft)
    {
        Document? document = await _store.GetAsync(id);
        if (document is null) return NotFound();

        // The resource is loaded first, then the decision is made on it.
        AuthorizationResult allowed = await _authorization.AuthorizeAsync(
            User, document, new SameAuthorRequirement());
        if (!allowed.Succeeded) return Forbid();

        await _store.UpdateAsync(id, draft);
        return NoContent();
    }
}
```

## Operations as Requirements

For CRUD-style resources, define one requirement per operation and
one handler per resource type:

```csharp
public static class DocumentOperations
{
    public static OperationAuthorizationRequirement Read =
        new() { Name = nameof(Read) };
    public static OperationAuthorizationRequirement Update =
        new() { Name = nameof(Update) };
    public static OperationAuthorizationRequirement Delete =
        new() { Name = nameof(Delete) };
}

public sealed class DocumentAuthorizationHandler
    : AuthorizationHandler<OperationAuthorizationRequirement, Document>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Document resource)
    {
        string? userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (requirement.Name == nameof(DocumentOperations.Read) &&
            (resource.IsPublic || resource.AuthorId == userId))
            context.Succeed(requirement);

        if (requirement.Name == nameof(DocumentOperations.Update) &&
            resource.AuthorId == userId)
            context.Succeed(requirement);

        if (requirement.Name == nameof(DocumentOperations.Delete) &&
            (resource.AuthorId == userId || context.User.IsInRole("Admin")))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
```

## Resource-Based vs Policy-Based

| | Policy-based | Resource-based |
| --- | --- | --- |
| Decided from | User's claims and roles | User + the resource |
| Declared with | `[Authorize(Policy = "...")]` | `AuthorizeAsync(User, resource, ...)` |
| Evaluated | Before the handler runs | Inside the handler, after loading the resource |
| Example | "Only Admins may open this page" | "Only the author may edit this document" |

Use policies for coarse, user-only rules and resource-based checks
for ownership and per-record rules. They compose: an endpoint can
require the `Editor` policy *and* pass the resource check.

## Gotchas

- **Load the resource before authorizing.** A resource check needs
  the resource; do the authorization after the `NotFound` check, so
  a missing document returns 404 instead of leaking its existence
  through a 403.
- **Return `Forbid()`, not `Unauthorized()`.** The user *is*
  authenticated — they are just not allowed. `Forbid()` produces a
  403; `Unauthorized()` produces a 401 and can trigger a login
  redirect on an API.
- **Handlers are singletons by default.** Do not store per-request
  state in them; resolve scoped services through
  `context.Resource` or inject them via the handler's constructor
  with care (a singleton handler cannot take a scoped dependency
  directly).
- **Failing open is the danger.** A handler that never calls
  `context.Succeed` denies access — the safe default. Make sure
  every legitimate case has a `Succeed` path, or the feature will
  look broken rather than secure.

## Key Takeaways

- Policy-based authorization decides from the user alone;
  resource-based authorization decides from the user *and* the
  resource — ownership needs the second kind.
- Load the resource first, then authorize: a missing document
  returns 404 instead of leaking its existence through a 403.
- Return `Forbid()` (403), not `Unauthorized()` (401) — the user is
  authenticated, just not allowed.
- A handler that never calls `context.Succeed` denies access, which
  is the safe default — make sure every legitimate case has a
  `Succeed` path.
- Authorization handlers are singletons: keep no per-request state
  in them.
