# ASP.NET Core OpenAPI Transformers (.NET 9)

.NET 9 added built-in OpenAPI generation (`Microsoft.AspNetCore.OpenApi`), so a Minimal API no longer needs Swashbuckle just to produce a document. Transformers are the customisation hook: callbacks or classes that modify the generated document, operations, or schemas before it is served.

## Registering OpenAPI and Transformers

`AddOpenApi` accepts an options action. Inside it, `AddDocumentTransformer`, `AddOperationTransformer`, and `AddSchemaTransformer` register transformers, and `MapOpenApi` exposes the document (by default at `/openapi/v1.json`).

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "Orders API";
        return Task.CompletedTask;
    });
});
var app = builder.Build();
app.MapOpenApi();
app.MapGet("/orders", () => Results.Ok(new[] { "A-100" }));
app.Run();
```
Transformers run in the order they were added, each receiving the previous one's output.

## Document Transformers: Adding a Security Scheme

A document transformer sees the whole `OpenApiDocument`, so it is the place for global additions such as a Bearer security scheme. A class implementing `IOpenApiDocumentTransformer` is easier to test than a delegate and can take injected services; register it with `AddDocumentTransformer<T>()`.

```csharp
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;
public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document,
        OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http, Scheme = "bearer",
            BearerFormat = "JWT", In = ParameterLocation.Header,
            Description = "Enter a JWT access token."
        };
        return Task.CompletedTask;
    }
}

// Registration: options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
```

The context exposes `DocumentName` and `ApplicationServices`, so a transformer can resolve services from DI.

## Operation Transformers

An operation transformer runs once per endpoint and can adjust summaries, descriptions, tags, or responses. Its context carries the endpoint's `ApiDescription`, so you can branch on route or metadata.

```csharp
options.AddOperationTransformer((operation, context, cancellationToken) =>
{
    operation.Summary ??= "No summary provided.";
    if (context.Description.RelativePath?.StartsWith("admin") == true)
        operation.Tags = [new OpenApiTag { Name = "Admin" }];
    return Task.CompletedTask;
});
```

The class form is `IOpenApiOperationTransformer` with the analogous `TransformAsync` signature.

## Schema Transformers

A schema transformer runs for each generated JSON schema. The context provides `JsonTypeInfo` for the type and, for parameter schemas, `ParameterDescription`. A typical use is stamping descriptions onto specific types:

```csharp
options.AddSchemaTransformer((schema, context, cancellationToken) =>
{
    if (context.JsonTypeInfo.Type == typeof(decimal))
        schema.Description ??= "Monetary amount in PKR.";
    return Task.CompletedTask;
});
```

The class form is `IOpenApiSchemaTransformer` with the analogous `TransformAsync` signature.

## Pitfalls

- Transformers mutate the document in place; forgetting to initialise `document.Components` first throws a `NullReferenceException`.
- Adding a security scheme does not apply it to operations — endpoints still need a security requirement before clients send the header.
- Transformer classes are resolved from DI, so their constructor dependencies must be registered services.
- The built-in generator produces the document only, no Swagger UI; pair it with a UI package such as Scalar for an interactive page.
- Transformers run at document-generation time, so keep them fast and free of per-request state.

## Key Takeaways

- .NET 9's built-in OpenAPI is customised through document, operation, and schema transformers registered inside `AddOpenApi`.
- Each transformer has a delegate form and a class form (`IOpenApiDocumentTransformer`, `IOpenApiOperationTransformer`, `IOpenApiSchemaTransformer`).
- Document transformers handle global concerns like security schemes; operation and schema transformers refine endpoints and types.
- Transformers run in registration order and mutate the generated model in place.
