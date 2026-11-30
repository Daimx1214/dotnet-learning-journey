# URL Rewriting Middleware in ASP.NET Core

URL rewriting changes a request's path (or scheme/host) inside the pipeline, before routing runs. A *rewrite* is invisible to the client — the browser URL stays the same while the app serves different content — while a *redirect* sends a 3xx response telling the client to request a different URL. Both are configured with `RewriteOptions` and the `UseRewriter` middleware.

## Basic Redirects and Rewrites

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var options = new RewriteOptions()
    .AddRedirect("old-page", "new-page")          // 302 by default
    .AddRedirect("legacy/(.*)", "modern/$1")      // regex with capture groups
    .AddRewrite("products/(.*)", "catalog/$1", skipRemainingRules: true);

app.UseRewriter(options);
app.Run();
```

`AddRedirect` issues a redirect response; `AddRewrite` changes `Request.Path` internally and continues down the pipeline. Rules run in the order they are added, and `skipRemainingRules: true` stops processing further rules once one matches — useful for the first, most specific rule.

## Permanent vs Temporary Redirects

```csharp
var options = new RewriteOptions()
    .AddRedirectToHttpsPermanent()                    // 301 to HTTPS
    .AddRedirect("temp-offer", "offers", 302)         // temporary
    .AddRedirect("moved-page", "new-page", 301);      // permanent
```

Use 301 only when the move is truly permanent: browsers and search engines cache 301s aggressively, so a wrong 301 is hard to undo. Use 302 for temporary moves, A/B tests, or anything you might revert. `AddRedirectToHttpsPermanent` is the common way to force HTTPS; in practice `UseHttpsRedirection` is the simpler, preferred option for that job.

## Regex Rules and Custom Rules

```csharp
var options = new RewriteOptions()
    // Rewrite /blog/2024/my-post to /posts/my-post (dropping the year)
    .AddRewrite(@"blog/\d{4}/(.*)", "posts/$1", skipRemainingRules: true)
    // Custom rule: add a trailing slash to extensionless paths
    .Add(new RedirectToTrailingSlashRule());

public sealed class RedirectToTrailingSlashRule : IRule
{
    public void ApplyRule(RewriteContext context)
    {
        var path = context.HttpContext.Request.Path.Value ?? string.Empty;
        if (path.Length > 1 && !path.EndsWith('/') && !Path.HasExtension(path))
        {
            var response = context.HttpContext.Response;
            response.StatusCode = StatusCodes.Status301MovedPermanently;
            context.Result = RuleResult.EndResponse;
            response.Headers.Location = path + '/';
        }
    }
}
```

`IRule` gives full control: inspect the request, rewrite the path, or end the response yourself. `RuleResult.EndResponse` stops the pipeline, `RuleResult.ContinueRules` lets later rules run, and `RuleResult.SkipRemainingRules` jumps past the rest.

## Rewriting vs Redirects: When to Use Which

| Scenario | Use |
|---|---|
| Old URL must keep working for SEO/bookmarks | 301 redirect |
| Temporary campaign or maintenance page | 302 redirect |
| Friendly URL maps to an internal route | Rewrite |
| Enforce HTTPS or a canonical host | Redirect (or `UseHttpsRedirection`) |
| Move logic owned by routing (e.g. slug → id) | Endpoint routing, not rewriting |

Rewriting runs before routing, so a rewritten path is what routing sees — that is why it works for friendly URLs. But do not use rewriting as a substitute for routing: if the mapping needs database lookups or per-user logic, do it in an endpoint or a controller, not in a rewrite rule.

## Key takeaways

- `UseRewriter` with `RewriteOptions` runs before routing: rewrites change the path invisibly, redirects send a 3xx to the client.
- Rules run in order; `skipRemainingRules: true` stops later rules from running after a match.
- Use 301 only for permanent moves (browsers cache them); use 302 for anything temporary.
- `IRule` lets you write custom logic for cases the built-in `AddRedirect`/`AddRewrite` helpers cannot express.
- Prefer routing for logic-driven URL mapping, and `UseHttpsRedirection` for the simple HTTPS-enforcement case.
