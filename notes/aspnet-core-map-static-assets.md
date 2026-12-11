# `MapStaticAssets` in ASP.NET Core

ASP.NET Core 9 introduces `MapStaticAssets`, a replacement for
`UseStaticFiles` for assets that are known at build and publish time.
It serves files from `wwwroot` with fingerprinting, compression, and
long-lived cache headers generated during the build.

## What Changes Compared to `UseStaticFiles`

`UseStaticFiles` serves whatever is on disk at runtime and relies on
ETags for caching. `MapStaticAssets` instead uses a manifest created
at build time: each file gets a content-based fingerprint in its URL,
precompressed variants (gzip and Brotli) are produced at publish, and
responses carry cache headers that let browsers keep the file
indefinitely, because a changed file gets a new URL.

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();

var app = builder.Build();

app.MapStaticAssets();
app.MapRazorPages();
app.Run();
```

In Razor, reference assets through the tag helpers or `@Assets[...]`
so the fingerprinted URL is emitted into the HTML.

```html
<link rel="stylesheet" href="@Assets["app.css"]" />
<script src="@Assets["app.js"]"></script>
```

For Blazor Web Apps, the framework templates already wire this up,
including the import map for fingerprinted modules.

## Why Fingerprinting Helps

With a hash in the URL, a deploy never serves a stale stylesheet:
new content means a new URL, while old URLs can be cached forever.
This removes the classic "hard refresh after deploy" problem without
manual version query strings.

## When `UseStaticFiles` Is Still Needed

`MapStaticAssets` only serves assets known at build time. Files
uploaded by users, generated at runtime, or served from a custom
provider outside `wwwroot` still need `UseStaticFiles` with a
`PhysicalFileProvider`. The two can coexist in one app.

```csharp
app.MapStaticAssets();

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(builder.Environment.ContentRootPath, "uploads")),
    RequestPath = "/uploads",
});
```

## Pitfalls and When to Use

- Hard-coded paths like `/app.css` in markup bypass fingerprinting;
  use `@Assets[...]` or the `asp-append-version` replacement so URLs
  stay correct.
- Assets added after publish are not in the manifest and return 404.
- Compression happens at publish time, so publish output is larger;
  that trade buys smaller responses with zero runtime CPU cost.
- During development the manifest is regenerated on build, so a
  missing asset usually means the file is not under `wwwroot` or the
  project was not rebuilt.
- Requires .NET 9; on .NET 8 and earlier keep using `UseStaticFiles`.

## Key Takeaways

- `MapStaticAssets` is the .NET 9 way to serve `wwwroot` assets.
- Build-time fingerprinting enables permanent browser caching.
- Gzip and Brotli variants are precompressed at publish.
- Reference assets via `@Assets[...]` to get fingerprinted URLs.
- Runtime or uploaded files still need `UseStaticFiles`.
