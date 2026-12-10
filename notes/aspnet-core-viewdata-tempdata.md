# ViewData, ViewBag, and TempData in ASP.NET Core

Controllers sometimes need to pass small pieces of data to a view outside the
main model — a page title, a status message, a dropdown list. ASP.NET Core
offers three mechanisms, and picking the right one depends on how long the
data must live.

## ViewData

`ViewData` is a dictionary that lives for a single request: values set in the
controller are available in the view rendered by that same request.

```csharp
public IActionResult Index()
{
    ViewData["Title"] = "Products";
    ViewData["Count"] = 42;
    return View();
}
```

```cshtml
<h1>@ViewData["Title"]</h1>
<p>@ViewData["Count"] items</p>
```

Values are stored as `object`, so reading them back needs a cast or relies on
`ToString()` during rendering.

## ViewBag

`ViewBag` is a dynamic wrapper over the same `ViewData` dictionary — the two
are interchangeable:

```csharp
ViewBag.Title = "Products";
// identical storage:
Console.WriteLine(ViewData["Title"]); // Products
```

```cshtml
<h1>@ViewBag.Title</h1>
```

Because it is dynamic, a typo in a `ViewBag` property name fails silently at
runtime (renders nothing) instead of producing a compile error.

## TempData

`TempData` survives one redirect. It is backed by a cookie by default (or by
session if configured), which makes it the right tool for "flash messages"
after a POST-redirect-GET flow:

```csharp
[HttpPost]
public IActionResult Create(Product product)
{
    // save product...
    TempData["Message"] = "Product created successfully.";
    return RedirectToAction(nameof(Index));
}
```

```cshtml
@if (TempData["Message"] is string message)
{
    <div class="alert">@message</div>
}
```

Reading a `TempData` value marks it for deletion at the end of the request.
Use `TempData.Peek("Message")` to read without consuming, and
`TempData.Keep("Message")` to retain a value that was already read.

## Choosing Between Them

- Same request, controller to view: prefer a strongly typed view model;
  use `ViewData` for small extras like the page title.
- Across a redirect: `TempData`, and only for small strings.
- Anything larger or structured: put it in the view model or re-query it.

## Pitfalls

- `ViewData` and `ViewBag` do not survive a redirect — the next request
  starts with an empty dictionary.
- The default cookie-based `TempData` provider has size limits and the data
  travels to the client (encrypted, but still visible in size). Never store
  secrets or large objects in it.
- Complex objects in `TempData` must be serialized to JSON manually; only
  simple types round-trip automatically.
- Overusing `ViewBag` hides the contract between controller and view.
  A view model makes missing data a compile-time or obvious runtime error.

## Key Takeaways

- `ViewData` and `ViewBag` share one per-request dictionary.
- `TempData` carries small values across exactly one redirect.
- Reading `TempData` consumes it; `Peek` and `Keep` adjust that behavior.
- Prefer strongly typed view models; use these for small extras only.
