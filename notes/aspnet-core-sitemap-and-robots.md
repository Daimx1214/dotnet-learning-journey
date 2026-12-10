# Sitemap and robots.txt in ASP.NET Core

Search engines discover pages by crawling links, but two plain-text helpers
make their job easier: `robots.txt` tells crawlers what they may fetch, and
a sitemap lists the URLs you want indexed. ASP.NET Core has no built-in
generator for either, so both are served as static files or small endpoints.

## robots.txt as a Static File

The simplest approach is a file in `wwwroot/robots.txt`, served by the
static files middleware at `/robots.txt`:

```text
User-agent: *
Disallow: /admin/
Disallow: /account/

Sitemap: https://example.com/sitemap.xml
```

`Disallow` blocks crawling of matching paths. It is a request, not a
security mechanism — well-behaved crawlers obey it, attackers do not, and
the paths listed are visible to anyone who fetches the file.

## Generating a Sitemap Dynamically

When URLs come from a database (products, blog posts), generate the XML in
an endpoint or controller action:

```csharp
app.MapGet("/sitemap.xml", async (AppDbContext db, HttpContext http) =>
{
    var products = await db.Products
        .Select(p => new { p.Id, p.UpdatedAt })
        .ToListAsync();

    var ns = XNamespace.Get("http://www.sitemaps.org/schemas/sitemap/0.9");
    var doc = new XDocument(
        new XElement(ns + "urlset",
            products.Select(p => new XElement(ns + "url",
                new XElement(ns + "loc",
                    $"{http.Request.Scheme}://{http.Request.Host}/products/{p.Id}"),
                new XElement(ns + "lastmod",
                    p.UpdatedAt.ToString("yyyy-MM-dd"))))));

    return Results.Content(doc.ToString(), "application/xml");
});
```

Each `<url>` needs a `<loc>` with an absolute URL; `<lastmod>`, `<changefreq>`,
and `<priority>` are optional hints that search engines may ignore.

## Sitemap Index for Large Sites

A single sitemap may contain at most 50,000 URLs and 50 MB uncompressed.
Beyond that, publish a sitemap index that points to several sitemap files:

```xml
<?xml version="1.0" encoding="UTF-8"?>
<sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
  <sitemap>
    <loc>https://example.com/sitemaps/products.xml</loc>
  </sitemap>
  <sitemap>
    <loc>https://example.com/sitemaps/posts.xml</loc>
  </sitemap>
</sitemapindex>
```

## Pitfalls

- URLs in a sitemap must be absolute and on the same host as the sitemap;
  relative paths are invalid.
- Do not list pages that are blocked in `robots.txt`, redirect elsewhere, or
  return errors — conflicting signals waste crawl budget.
- `Disallow` prevents crawling but not indexing: a blocked URL can still
  appear in results if other pages link to it. Use a `noindex` meta tag
  (which requires the page to be crawlable) to keep it out of the index.
- Regenerating a huge sitemap on every request is wasteful. Cache the XML or
  generate it on a schedule and serve the stored copy.
- In development, a permissive `robots.txt` copied to production by accident
  can expose staging paths; keep environment-specific files separate.

## Key Takeaways

- `wwwroot/robots.txt` is served automatically; it guides crawlers, it does
  not secure anything.
- Generate `sitemap.xml` from data when URLs are dynamic, with absolute URLs.
- Split into a sitemap index beyond 50,000 URLs.
- Keep robots rules, sitemap entries, and `noindex` tags consistent.
