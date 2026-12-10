# Custom Model Binders in ASP.NET Core

Model binding maps request data (route, query, headers, form) onto
action parameters. When a value needs parsing logic the built-in
binders cannot express — say a `DateRange` sent as `2026-01-01..2026-01-31`
— you write a custom `IModelBinder`.

## The type to bind

```csharp
public readonly record struct DateRange(DateOnly From, DateOnly To);
```

## The binder

```csharp
public class DateRangeModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext context)
    {
        var value = context.ValueProvider
            .GetValue(context.ModelName).FirstValue;

        if (string.IsNullOrWhiteSpace(value))
            return Task.CompletedTask; // leave unset; validation decides

        var parts = value.Split("..", StringSplitOptions.TrimEntries);
        if (parts.Length == 2 &&
            DateOnly.TryParse(parts[0], out var from) &&
            DateOnly.TryParse(parts[1], out var to) &&
            from <= to)
        {
            context.Result = ModelBindingResult.Success(
                new DateRange(from, to));
        }
        else
        {
            context.ModelState.TryAddModelError(
                context.ModelName,
                "Use the format yyyy-MM-dd..yyyy-MM-dd.");
        }
        return Task.CompletedTask;
    }
}
```

Contract: read from `context.ValueProvider` (not `HttpContext`), set
`context.Result` only on success, report errors via `ModelState`.

## Wiring it up

Option 1: an attribute on the parameter or type.

```csharp
[ModelBinder(BinderType = typeof(DateRangeModelBinder))]
public readonly record struct DateRange(DateOnly From, DateOnly To);
```

Option 2: a provider registered globally, checked before the
built-in providers:

```csharp
public class DateRangeBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.ModelType == typeof(DateRange)
            ? new BinderTypeModelBinder(typeof(DateRangeModelBinder))
            : null;
}

builder.Services.AddControllers(options =>
    options.ModelBinderProviders.Insert(0, new DateRangeBinderProvider()));
```

## Using it

```csharp
[HttpGet("report")]
public IActionResult Report(DateRange range) =>
    Ok(new { range.From, range.To });
```

`GET /report?range=2026-01-01..2026-01-31` binds successfully.
`GET /report?range=soon` adds a model error; with `[ApiController]`
the framework automatically returns `400` with the error details.

## Worked example

Request: `?range=2026-02-10..2026-02-01` (from after to). The split
succeeds and both dates parse, but `from <= to` is false, so the
binder adds the format error and leaves `Result` unset. The action
never runs; the client gets a 400 explaining the expected format.
That is the desired behaviour: invalid input is a client error, not
a 500.

## Pitfalls

- Throwing inside a binder produces a 500; always use `ModelState`.
- Binders are for simple values; for JSON bodies use input formatters
  or a `JsonConverter` instead.
- A provider inserted at index 0 runs for every parameter; keep its
  type check cheap and exact.
- Async binders must complete the returned task; do not block.

## Key Takeaways

- Custom binders parse non-standard request values into typed objects.
- Read from the value provider, report errors via `ModelState`.
- Wire up via `[ModelBinder]` attribute or a binder provider.
- With `[ApiController]`, binding errors become automatic 400s.
