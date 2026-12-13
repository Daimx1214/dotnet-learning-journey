# ASP.NET Core Built-in OpenAPI (.NET 9)

.NET 9 ships first-party OpenAPI document generation in the `Microsoft.AspNetCore.OpenApi` package. It produces an OpenAPI 3.1 JSON document describing your Minimal API (and controller) endpoints, without any third-party dependency. It generates the document only — there is no bundled Swagger UI.

## Setup

Install `Microsoft.AspNetCore.OpenApi`, register the service, and map the endpoint:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // serves /openapi/v1.json by default
}
app.MapGet("/users/{id:int}", (int id) => new User(id, "Daim"))
   .WithName("GetUser");
app.Run();
record User(int Id, string Name);
```

`MapOpenApi()` defaults to the route pattern `/openapi/{documentName}.json`, and `AddOpenApi()` with no arguments registers a document named `v1`, hence `/openapi/v1.json`. You can register several documents, for example `AddOpenApi("internal")`, and each gets its own URL.

## Describing Endpoints


```csharp
app.MapPost("/users", (CreateUserRequest request) => Results.Created())
   .WithSummary("Create a user")
   .WithDescription("Creates a user and returns 201.")
   .WithTags("Users")
   .Produces<User>(StatusCodes.Status201Created)
   .ProducesValidationProblem();
```

Typed results such as `Results<Ok<User>, NotFound>` also feed the response schema automatically, which is another reason to prefer them in Minimal APIs.

## Transformers

Transformers customise the generated document at three levels: document, operation, and schema. They are registered in `AddOpenApi` options.

```csharp
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Info.Title = "Users API";
        document.Info.Version = "1.0";
        return Task.CompletedTask;
    });
    options.AddOperationTransformer((operation, context, ct) =>
    {
        operation.Responses ??= new();
        operation.Responses["500"] = new() { Description = "Server error" };
        return Task.CompletedTask;
    });
});
```

Schema transformers (`AddSchemaTransformer`) run per generated schema and are the place to tweak examples, formats, or descriptions for specific types.

## XML Comments

In .NET 9, XML documentation comments on Minimal API handlers and types are picked up when XML doc generation is enabled in the project:

```xml
<PropertyGroup>
  <GenerateDocumentationFile>true</GenerateDocumentationFile>
</PropertyGroup>
```

Summaries on handler methods and DTO properties then flow into the document without extra attributes. Note this support arrived with .NET 9; earlier versions ignored XML comments in the built-in generator.

## Versus Swashbuckle

- Built-in: first-party, OpenAPI 3.1, fast, no UI, fewer customisation hooks.
- Swashbuckle: OpenAPI 3.0 by default, bundles Swagger UI, large ecosystem of filters, but it is a third-party dependency that lagged .NET releases.
- For a UI with the built-in document, add Scalar or Swagger UI separately and point it at `/openapi/v1.json`.

## Pitfalls

- Mapping `MapOpenApi()` unconditionally exposes your full API surface in production; gate it behind the Development environment or authorization.
- The document is generated at runtime on first request, so the first hit is slower; it is cached afterwards.
- Anonymous return types produce weak schemas — use named DTO records.
- It describes endpoints; it does not validate requests against the document.

## Key Takeaways

- `AddOpenApi()` + `MapOpenApi()` serves `/openapi/v1.json` in .NET 9.
- It emits OpenAPI 3.1 and includes no UI; add Scalar/Swagger UI yourself.
- Document, operation, and schema transformers customise the output.
- XML comments flow in when `GenerateDocumentationFile` is enabled.
- Keep the endpoint out of production unless you mean to publish it.
