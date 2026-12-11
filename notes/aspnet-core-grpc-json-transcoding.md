# gRPC JSON Transcoding in ASP.NET Core

gRPC services normally speak binary Protobuf over HTTP/2, which
browsers and simple HTTP tools cannot call directly. gRPC JSON
transcoding lets the same service also answer REST-style JSON
requests, by annotating methods with HTTP rules in the `.proto` file.

## How It Works

Transcoding is provided by the `Microsoft.AspNetCore.Grpc.JsonTranscoding`
package. You describe the HTTP mapping with `google.api.http`
annotations, and ASP.NET Core generates JSON endpoints that translate
the HTTP request into a gRPC call and the Protobuf response back into
JSON. One implementation serves both kinds of clients.

```proto
syntax = "proto3";
import "google/api/annotations.proto";

service Greeter {
  rpc SayHello (HelloRequest) returns (HelloReply) {
    option (google.api.http) = {
      get: "/v1/greeter/{name}"
    };
  }
}

message HelloRequest {
  string name = 1;
}

message HelloReply {
  string message = 1;
}
```

A `GET /v1/greeter/Ali` request then returns
`{ "message": "Hello Ali" }` as JSON.

## Enabling Transcoding

Register the transcoding services and map the gRPC service as usual.
The JSON endpoints appear automatically from the annotations.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc().AddJsonTranscoding();

var app = builder.Build();
app.MapGrpcService<GreeterService>();
app.Run();
```

The project file must include the annotations proto files, which the
package provides, and generate server code from the `.proto` file.

## Mapping Rules

- Path segments like `{name}` bind to request fields; nested fields
  use dots, for example `{book.name}`.
- Query string values bind to remaining scalar fields.
- For `POST` and `PUT`, `body: "*"` maps the whole JSON body to the
  request message, or `body: "field"` maps it to one field.
- Response fields can be unwrapped with `response_body`.

```proto
rpc CreateBook (CreateBookRequest) returns (Book) {
  option (google.api.http) = {
    post: "/v1/books"
    body: "book"
  };
}
```

## Pitfalls and When to Use

- Transcoding is for unary calls; client, server, and bidirectional
  streaming do not translate to plain HTTP semantics.
- JSON field names follow the Protobuf JSON mapping, which converts
  `snake_case` to `camelCase` by default; check generated names
  before publishing an API contract.
- Errors come back as gRPC status mapped to HTTP status codes with a
  JSON error body, which differs from ASP.NET Core ProblemDetails.
- It shines for public APIs that need both efficient gRPC clients and
  browser-friendly JSON, without maintaining two implementations.
- Keep the `.proto` annotations as the single source of truth; hand
  written controllers beside them invite drift.

## Key Takeaways

- JSON transcoding exposes gRPC methods as REST-style JSON endpoints.
- HTTP mappings live in `google.api.http` annotations in the proto.
- Enable it with `AddJsonTranscoding` on the gRPC builder.
- Path, query, and body bindings fill the request message.
- Streaming calls are not transcoded; unary calls only.
