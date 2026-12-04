# Typed HttpClient in ASP.NET Core: A Deep Dive

## The Problem with `new HttpClient()`

Creating an `HttpClient` per request exhausts sockets: each instance holds its connections open until the OS times them out, and under load the app runs out of ephemeral ports. Sharing one static instance avoids that, but a single long-lived client never picks up DNS changes. `IHttpClientFactory` solves both — it pools `HttpMessageHandler` instances, recycles them on a schedule (default 2 minutes), and hands out short-lived `HttpClient` objects backed by the pool.

A **typed client** is the cleanest way to use the factory: a purpose-built class that takes an `HttpClient` in its constructor and exposes domain methods (`GetWeatherAsync`, `CreateOrderAsync`) instead of raw `GetAsync` calls scattered through services.

## Registering a Typed Client

```csharp
public sealed class WeatherClient
{
    private readonly HttpClient _http;

    public WeatherClient(HttpClient http) => _http = http;

    public async Task<WeatherForecast?> GetForecastAsync(string city, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"/forecast?city={Uri.EscapeDataString(city)}", ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<WeatherForecast>(ct);
    }
}

// Program.cs
builder.Services.AddHttpClient<WeatherClient>(client =>
{
    client.BaseAddress = new Uri("https://api.weather.example/");
    client.Timeout = TimeSpan.FromSeconds(10);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});
```

`AddHttpClient<T>` registers `T` as transient and injects a pre-configured `HttpClient` into it. The configuration delegate runs once per named client, so the base address and headers are set in one place. The factory, not your code, owns the handler lifetime — never dispose the injected `HttpClient` and never wrap it in `using`.

## DI Lifetime: What Lives Where

| Piece | Lifetime | Notes |
|-------|----------|-------|
| `HttpClient` injected into the typed client | Transient, per resolution | Cheap: the underlying handler is pooled and shared |
| The typed client itself | Transient by default | Add `AddHttpClient<T>().SetHandlerLifetime(...)` to change handler recycling, not the client |
| `HttpMessageHandler` in the pool | Pooled, recycled every 2 minutes by default | Recycling is what picks up DNS changes |

The common mistake is registering the typed client as a singleton and caching the `HttpClient` yourself. Let the factory create it per scope; the pooling happens underneath.

## Named vs Typed Clients

| | Typed client | Named client |
|--|--------------|--------------|
| How you use it | Inject `WeatherClient` directly | Inject `IHttpClientFactory`, call `CreateClient("weather")` |
| Configuration | In `AddHttpClient<T>` | In `AddHttpClient("weather", ...)` |
| Best for | A real API with a small set of operations | Dynamic or string-driven client selection, legacy code |
| Discoverability | Method names show what the API does | Raw `HttpClient` calls at each call site |

Rule of thumb: if the API has a stable shape, write a typed client. Use named clients only when the client to use is decided at runtime by a string, or when retrofitting code that already takes an `IHttpClientFactory`.

## Adding Polly Resilience

A typed client is the natural place to attach resilience policies. With the `Microsoft.Extensions.Http.Resilience` package, the standard resilience handler gives retries, circuit breaking and timeouts with one call:

```csharp
builder.Services.AddHttpClient<WeatherClient>(client =>
{
    client.BaseAddress = new Uri("https://api.weather.example/");
})
.AddStandardResilienceHandler(options =>
{
    options.Retry.MaxRetryAttempts = 3;
    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);
});
```

With plain Polly (`Microsoft.Extensions.Http.Polly`), the same idea is explicit:

```csharp
var retry = HttpPolicyExtensions
    .HandleTransientHttpError()
    .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

builder.Services.AddHttpClient<WeatherClient>()
    .AddPolicyHandler(retry);
```

Keep policies on the client registration, not inside the typed client's methods: the method stays a plain HTTP call, and the policy is visible, testable and shared. Remember that retries only make sense for idempotent operations — retrying a `POST` that creates a resource can create it twice, so scope retry policies to `GET` calls or make the downstream operation idempotent.

## Testing with a Mock Handler

Because the typed client only depends on `HttpClient`, testing it needs no HTTP server — inject a client built on a fake handler:

```csharp
sealed class FakeHandler : HttpMessageHandler
{
    private readonly HttpResponseMessage _response;
    public FakeHandler(HttpResponseMessage response) => _response = response;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        LastRequest = request;
        return Task.FromResult(_response);
    }

    public HttpRequestMessage? LastRequest { get; private set; }
}

[Fact]
public async Task GetForecastAsync_CallsExpectedUrl()
{
    var json = """{"city":"Multan","temperatureC":31}""";
    var handler = new FakeHandler(new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    });
    var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.weather.example/") };
    var client = new WeatherClient(http);

    var forecast = await client.GetForecastAsync("Multan");

    Assert.Equal(31, forecast?.TemperatureC);
    Assert.Equal("/forecast?city=Multan", handler.LastRequest?.RequestUri?.PathAndQuery);
}
```

This tests the typed client's real behaviour — URL building, deserialisation, status handling — without the network. To test the Polly policies themselves, use `Microsoft.Extensions.Http.Resilience` test helpers or point the factory at a handler that fails a known number of times and assert the call count.

## Common Mistakes

- **Disposing the injected client.** `using var client = ...` inside the typed client disposes the shared handler and defeats pooling.
- **Setting `BaseAddress` per call.** Set it once in registration; per-call `new Uri(...)` strings drift and break when the API host changes.
- **Retrying non-idempotent calls.** A retried `POST` can double-charge or double-create; keep retries to reads or idempotent writes.
- **Reading the response twice.** `ReadFromJsonAsync` consumes the content stream; buffer it first if you need the raw body for logging.
- **Catching everything and returning null.** Let `HttpRequestException` and non-success statuses surface (or map them to a domain result type); silent nulls hide outages.

## Key Takeaways

- Typed clients wrap `HttpClient` in a domain class registered with `AddHttpClient<T>`; the factory pools handlers, so socket exhaustion and stale DNS both go away.
- Never dispose the injected `HttpClient` — the factory owns the handler lifetime, and handlers recycle every 2 minutes by default.
- Prefer typed clients over named clients for any API with a stable shape; named clients fit only runtime string-driven selection.
- Attach resilience (retry, circuit breaker, timeout) at registration with `AddStandardResilienceHandler` or Polly, and only retry idempotent operations.
- Test a typed client by injecting an `HttpClient` built on a fake `HttpMessageHandler` — no test server needed, and the URL, status handling and deserialisation are all genuinely exercised.
