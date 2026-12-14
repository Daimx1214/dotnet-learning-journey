# C# System.Net.Http.Json

`System.Net.Http.Json` (built into .NET 5+) adds JSON convenience methods to `HttpClient` and `HttpContent`, built on `System.Text.Json`. It removes the boilerplate of serializing a request body, setting the `application/json` content type, and deserializing the response by hand.

## GET and Read

```csharp
using System.Net.Http.Json;

using var client = new HttpClient { BaseAddress = new Uri("https://api.example.com/") };

// GET + deserialize in one call:
List<WeatherForecast>? forecasts =
    await client.GetFromJsonAsync<List<WeatherForecast>>("weatherforecast");

// Or read JSON from any response content:
using HttpResponseMessage response = await client.GetAsync("weatherforecast");
response.EnsureSuccessStatusCode();
var data = await response.Content.ReadFromJsonAsync<List<WeatherForecast>>();
```

## POST and PUT

`PostAsJsonAsync` and `PutAsJsonAsync` serialize the value as the request body and return the raw `HttpResponseMessage`, so you decide how to handle the result:

```csharp
var newForecast = new WeatherForecast(DateOnly.FromDateTime(DateTime.Now), 25, "Sunny");

using HttpResponseMessage response =
    await client.PostAsJsonAsync("weatherforecast", newForecast);

if (response.IsSuccessStatusCode)
{
    var created = await response.Content.ReadFromJsonAsync<WeatherForecast>();
}
```

For full control over the request (headers, method), build the body yourself with `JsonContent.Create(value)` and attach it to an `HttpRequestMessage`:

```csharp
using var request = new HttpRequestMessage(HttpMethod.Patch, "weatherforecast/1")
{
    Content = JsonContent.Create(newForecast),
};
using HttpResponseMessage response = await client.SendAsync(request);
```

## Options and Cancellation

Every method has overloads taking `JsonSerializerOptions` (for example `new JsonSerializerOptions(JsonSerializerDefaults.Web)` for camelCase, which is already the default behavior of these helpers) and a `CancellationToken`:

```csharp
var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
var item = await client.GetFromJsonAsync<WeatherForecast>("weatherforecast/1", options, ct);
```

## Error Handling

The helpers differ in what they throw, and this matters:

- `GetFromJsonAsync` throws `HttpRequestException` on a non-success status code, before trying to deserialize. It also throws `JsonException` for malformed JSON and `NotSupportedException` if the response content type is not JSON.
- `PostAsJsonAsync` / `PutAsJsonAsync` do **not** throw on error status codes — they return the response, and checking `IsSuccessStatusCode` (or calling `EnsureSuccessStatusCode()`) is your job. Error bodies are often JSON too, so you can `ReadFromJsonAsync<ProblemDetails>()` on failure.
- An empty response body (e.g. `204 No Content`) makes `ReadFromJsonAsync<T>` return `null` for reference types rather than throwing.

## Pitfalls

- Do not create a new `HttpClient` per request in real apps; use `IHttpClientFactory` or a shared instance to avoid socket exhaustion. The `using var client` above is only for short-lived console demos.
- Property name matching follows the web defaults (camelCase, case-insensitive), which can silently produce default values if your model expects exact PascalCase names and the API returns something else — check for nulls after deserializing.
- `GetFromJsonAsync` hiding the status code in an exception makes it a poor fit when 404 is an expected outcome; use `GetAsync` + `ReadFromJsonAsync` there.

## Key Takeaways

- `GetFromJsonAsync<T>`, `PostAsJsonAsync`, `PutAsJsonAsync`, and `ReadFromJsonAsync<T>` cover the common JSON-over-HTTP flow in one call each.
- `JsonContent.Create(value)` builds a JSON body for custom `HttpRequestMessage`s.
- `GetFromJsonAsync` throws `HttpRequestException` on non-success status; the POST/PUT helpers return the response for you to check.
- Pass `JsonSerializerOptions` and `CancellationToken` through the overloads when you need them.
