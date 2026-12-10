# Areas in ASP.NET Core MVC

An Area is a way to partition a large MVC application into functional
groups — for example an `Admin` area and a `Shop` area — each with its own
controllers, views, and models. Areas keep folder structure and routing
organized when a single `Controllers` folder becomes unwieldy.

## Folder Structure

By convention an area lives under `Areas/{AreaName}` with the same layout as
the project root:

```text
Areas/
  Admin/
    Controllers/
      DashboardController.cs
    Views/
      Dashboard/
        Index.cshtml
      Shared/
        _Layout.cshtml
    Models/
Controllers/
Views/
```

## Marking a Controller as Part of an Area

The `[Area]` attribute tells MVC which area a controller belongs to. Without
it, the controller is treated as a root controller even if it sits in the
area folder:

```csharp
using Microsoft.AspNetCore.Mvc;

namespace MyApp.Areas.Admin.Controllers;

[Area("Admin")]
public class DashboardController : Controller
{
    public IActionResult Index() => View();
}
```

## Routing to Areas

With conventional routing, add an area route before the default route. The
`{area:exists}` constraint ensures the segment only matches a real area:

```csharp
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

Now `/Admin/Dashboard/Index` reaches the area controller, while
`/Dashboard/Index` would look for a root `DashboardController`.

Attribute routing works too — put the area segment in the route template:

```csharp
[Area("Admin")]
[Route("Admin/[controller]/[action]")]
public class UsersController : Controller
{
    public IActionResult List() => View();
}
```

## Generating Links Across Areas

When linking between areas, pass the area name explicitly as a route value.
An empty string means "no area" (the root):

```csharp
// Link into the Admin area
<a asp-area="Admin" asp-controller="Dashboard" asp-action="Index">Admin</a>

// Link back out to the root
<a asp-area="" asp-controller="Home" asp-action="Index">Home</a>
```

```csharp
return RedirectToAction("Index", "Home", new { area = "" });
```

## Pitfalls

- Forgetting `[Area("...")]` is the most common bug: the URL 404s even
  though the file is in the right folder.
- Omitting `asp-area=""` on a link from inside an area keeps the current
  area, so a "Home" link silently points into the area and 404s.
- View lookup checks the area's `Views/Shared` before the root
  `Views/Shared`. An area `_Layout.cshtml` shadows the root layout for area
  pages — sometimes intended, sometimes a surprise.
- Two controllers with the same name in different areas are fine, but link
  generation must disambiguate with the area route value.

## Key Takeaways

- Areas partition a big MVC app into self-contained functional groups.
- Controllers need the `[Area]` attribute; folder placement alone is not enough.
- Register an `{area:exists}` route before the default route.
- Always state the area explicitly in links (`asp-area=""` for the root).
