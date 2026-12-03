# gRPC Reflection and Health Checks in ASP.NET Core

## Why Reflection and Health Checks Matter

A gRPC service is only useful if clients can discover it and operators can tell whether it is alive. Reflection lets tools query a running server for its service definitions, so a client can call a method without a local copy of the `.proto` file. Health checks expose a standard `grpc.health.v1` endpoint that load balancers and Kubernetes use to decide whether to send traffic. Together they turn a black-box service into one that is discoverable and observable.

## gRPC Reflection

The `Grpc.AspNetCore.Server.Reflection` package adds the `ServerReflection` service to your server. Register it in `Program.cs` alongside your gRPC services.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

var app = builder.Build();

app.MapGrpcService<GreeterService>();
app.MapGrpcReflectionService();

app.Run();
```

With reflection enabled, any tool that speaks the reflection protocol can list the services and download their descriptors at runtime. This is what makes `grpcurl` exploration possible without `.proto` files on disk.

## The grpc.health.v1 Protocol

The health checking protocol defines one service, `grpc.health.v1.Health`, with one method, `Check`, and one streaming method, `Watch`. A `Check` request carries a service name (empty string means the server as a whole) and the response is a status: `UNKNOWN`, `SERVING`, or `NOT_SERVING`. The protocol is deliberately tiny so that every language implementation and every load balancer can speak it.

```proto
syntax = "proto3";
package grpc.health.v1;

service Health {
  rpc Check(HealthCheckRequest) returns (HealthCheckResponse);
  rpc Watch(HealthCheckRequest) returns (stream HealthCheckResponse);
}

message HealthCheckRequest {
  string service = 1;
}

message HealthCheckResponse {
  enum ServingStatus {
    UNKNOWN = 0;
    SERVING = 1;
    NOT_SERVING = 2;
  }
  ServingStatus status = 1;
}
```

## Wiring Health Checks with Grpc.AspNetCore.HealthChecks

The `Grpc.AspNetCore.HealthChecks` package bridges ASP.NET Core's `IHealthCheck` system with the gRPC health protocol. Register your checks, then map the health service.

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.Services.AddGrpcHealthChecks()
    .AddCheck("database", () =>
        // Replace with a real check against your DbContext or connection.
        HealthCheckResult.Healthy("Database reachable."));

var app = builder.Build();

app.MapGrpcService<GreeterService>();
app.MapGrpcHealthChecksService();

app.Run();
```

`MapGrpcHealthChecksService` exposes `grpc.health.v1.Health` at the same address as your other services. The overall status is `SERVING` only when every registered check is healthy; a single failing check flips the aggregate to `NOT_SERVING`. Individual checks are also addressable by name, so a caller can ask about `"database"` specifically.

## Probing with grpcurl

`grpcurl` is the standard command-line client for this. With reflection enabled, no `.proto` file is needed. Note that ASP.NET Core serves gRPC over HTTP/2, so `grpcurl` needs plaintext mode (`-plaintext`) for a local HTTP endpoint, or TLS flags for a production endpoint.

```bash
# List the services the server exposes (requires reflection).
grpcurl -plaintext localhost:5000 list

# Describe one service.
grpcurl -plaintext localhost:5000 describe Greeter

# Call the health endpoint for the whole server.
grpcurl -plaintext localhost:5000 grpc.health.v1.Health/Check

# Call the health endpoint for one named service.
grpcurl -plaintext -d '{"service": "database"}' \
  localhost:5000 grpc.health.v1.Health/Check

# Call a real method (no .proto file needed when reflection is on).
grpcurl -plaintext -d '{"name": "Daim"}' \
  localhost:5000 Greeter/SayHello
```

## Use in Kubernetes

Kubernetes can probe a gRPC service directly with a `grpc` liveness or readiness probe (supported since Kubernetes 1.24), or indirectly through an HTTP endpoint. The gRPC probe calls `grpc.health.v1.Health/Check` on the container's port, so the service name in the probe must match a name your server reports.

```yaml
livenessProbe:
  grpc:
    port: 5000
    service: ""        # Empty string = overall server health.
  initialDelaySeconds: 5
  periodSeconds: 10
readinessProbe:
  grpc:
    port: 5000
    service: Greeter   # Only route traffic once this service is serving.
  initialDelaySeconds: 5
  periodSeconds: 5
```

A readiness probe that checks a specific service name is the sharper tool: the pod only receives traffic once that service reports `SERVING`, while the liveness probe guards against a wedged process.

## Key Takeaways

- gRPC reflection (`Grpc.AspNetCore.Server.Reflection`) lets tools discover services and descriptors at runtime, so clients and `grpcurl` work without local `.proto` files.
- The `grpc.health.v1` protocol is a single `Check` method returning `UNKNOWN`, `SERVING`, or `NOT_SERVING` for a named service or the server as a whole.
- `Grpc.AspNetCore.HealthChecks` bridges ASP.NET Core health checks to that protocol; the aggregate is `SERVING` only when every check is healthy.
- `grpcurl` with `-plaintext` lists services, describes them, and calls `Health/Check` against a local development server.
- Kubernetes `grpc` liveness and readiness probes call the same health endpoint, making the health service the single source of truth for traffic routing.
