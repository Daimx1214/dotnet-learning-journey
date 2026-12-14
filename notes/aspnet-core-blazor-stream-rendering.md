# Blazor Stream Rendering

Stream rendering, introduced with the Blazor Web App model in .NET 8, improves perceived load time for server-rendered pages that wait on slow asynchronous work. Instead of holding the whole HTML response until data arrives, the server sends a placeholder immediately and streams the real content into the same response when the data is ready.

## The Problem It Solves

With static server-side rendering (SSR), a page whose `OnInitializedAsync` awaits a slow database or API call blocks the entire response: the browser shows a blank page until the slowest component finishes. The user sees nothing — no layout, no navigation — for the full wait.

## Enabling It with [StreamRendering]

Mark the component with the `[StreamRendering]` attribute and write the async load as usual, rendering a placeholder while data is `null`:

```razor
@page "/weather"
@attribute [StreamRendering]
@inject WeatherService Weather

<h1>Weather</h1>

@if (forecasts is null)
{
    <p><em>Loading forecast...</em></p>
}
else
{
    <table>
        @foreach (var f in forecasts)
        {
            <tr><td>@f.Date</td><td>@f.TemperatureC °C</td></tr>
        }
    </table>
}

@code {
    private Forecast[]? forecasts;

    protected override async Task OnInitializedAsync()
    {
        forecasts = await Weather.GetForecastsAsync(); // slow call
    }
}
```

The server first flushes the page with the "Loading forecast..." placeholder, keeps the response open, and when `OnInitializedAsync` completes it streams an update that swaps the placeholder for the table — all within the original HTTP response, with no extra round trip and no SignalR circuit.

## How It Interacts with Enhanced Navigation

Blazor Web Apps use enhanced navigation: clicking an internal link fetches the new page and patches the DOM instead of doing a full browser load. Stream rendering works with it — during an enhanced navigation to a stream-rendered page, the placeholder is patched in first and the streamed update replaces it when ready, so in-app navigation feels responsive too. The small `blazor.web.js` script applies the streamed updates in both cases.

## When It Does Not Apply

Stream rendering only affects static SSR. Interactive render modes already handle async loading differently:

- **Interactive Server / WebAssembly / Auto**: the component renders a placeholder, then re-renders when the awaited task completes, over the circuit or locally. The attribute has no effect there.
- A component with an interactive render mode inside an SSR page streams only its prerendered placeholder; the interactive part takes over afterwards as usual.

It also only helps when the slow work is awaited during initialisation (`OnInitializedAsync` / `OnParametersSetAsync`). Blocking synchronous work before the first render still delays the placeholder itself.

## Pitfalls

- The response stays open until streaming finishes, so anything that buffers responses end-to-end (some proxies, or response-compression setups that hold the body) can defeat the benefit.
- Because headers and the first HTML flush early, you cannot change the HTTP status code or redirect after the placeholder has been sent; decide redirects and error statuses before awaiting slow work.
- Content that must be in the initial HTML for SEO or social-media previews should not be behind a streamed placeholder — crawlers may only see the placeholder.
- Each streamed component holds server resources for the duration of its async work; extremely long waits still tie up the request, just with better UX.

## Key Takeaways

- `[StreamRendering]` makes static SSR send a placeholder first and stream the finished content in the same response.
- It targets slow async work in `OnInitializedAsync` and works with enhanced navigation.
- Interactive render modes do not need it — they re-render on completion already.
- Early flushing means no late redirects/status changes, and streamed content may be invisible to crawlers.
